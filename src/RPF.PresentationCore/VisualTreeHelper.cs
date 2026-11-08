// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;

namespace System.Windows.Media;

/// <summary>Traverses the actual two-dimensional and three-dimensional visual tree.</summary>
public static class VisualTreeHelper
{
    /// <summary>Gets an owned visual child.</summary>
    /// <param name="reference">The reference value.</param>
    /// <param name="childIndex">The child index value.</param>
    /// <returns>The computed value.</returns>
    public static DependencyObject GetChild(DependencyObject reference, int childIndex)
    {
        ArgumentNullException.ThrowIfNull(reference);
        reference.VerifyAccess();
        return SceneTree.Child(reference, childIndex);
    }

    /// <summary>Gets the number of owned visual children.</summary>
    /// <param name="reference">The reference value.</param>
    /// <returns>The computed value.</returns>
    public static int GetChildrenCount(DependencyObject reference)
    {
        ArgumentNullException.ThrowIfNull(reference);
        reference.VerifyAccess();
        return SceneTree.Count(reference);
    }

    /// <summary>Gets the local geometry clip retained by a visual.</summary>
    /// <param name="reference">The visual whose clip is read.</param>
    /// <returns>The retained clip, or null when the visual has no clip.</returns>
#nullable disable annotations
    public static Geometry GetClip(Visual reference)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(reference);
        return reference.VisualClip;
    }

    /// <summary>Gets a visual's model bounds in the visual's local coordinate space.</summary>
    /// <param name="reference">The reference value.</param>
    /// <returns>The computed value.</returns>
    public static Rect3D GetContentBounds(Visual3D reference)
    {
        ArgumentNullException.ThrowIfNull(reference);
        reference.VerifyAccess();
        return reference.Model?.Bounds ?? Rect3D.Empty;
    }

    /// <summary>Gets the local two-dimensional content rectangle.</summary>
    /// <param name="reference">The reference value.</param>
    /// <returns>The computed value.</returns>
    public static Rect GetContentBounds(Visual reference)
    {
        ArgumentNullException.ThrowIfNull(reference);
        reference.VerifyAccess();
        return VisualInkBounds.GetContentBounds(reference);
    }

    /// <summary>Gets the opacity mask retained by a visual.</summary>
    /// <param name="reference">The visual whose opacity mask is read.</param>
    /// <returns>The retained brush, or null when the visual has no opacity mask.</returns>
#nullable disable annotations
    public static Brush GetOpacityMask(Visual reference)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(reference);
        return reference.VisualOpacityMask;
    }

    /// <summary>Gets the translation of a visual relative to its parent.</summary>
    /// <param name="reference">The visual whose offset is read.</param>
    /// <returns>The retained parent-relative translation.</returns>
    public static Vector GetOffset(Visual reference)
    {
        ArgumentNullException.ThrowIfNull(reference);
        return reference.VisualOffset;
    }

    /// <summary>Gets the local transform retained by a visual.</summary>
    /// <param name="reference">The visual whose transform is read.</param>
    /// <returns>The retained transform, or null when the visual has no transform.</returns>
#nullable disable annotations
    public static Transform GetTransform(Visual reference)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(reference);
        return reference.LocalTransform!;
    }

    /// <summary>Gets a drawing tree representing the visual's retained local content.</summary>
    /// <param name="reference">The visual whose content is read.</param>
    /// <returns>A mutable drawing tree, or null when the visual has no retained drawing.</returns>
#nullable disable annotations
    public static DrawingGroup GetDrawing(Visual reference)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(reference);
        reference.VerifyAccess();
        IReadOnlyList<DrawCommand>? commands = reference switch
        {
            DrawingVisual drawing => drawing.RetainedDrawingCommands,
            UIElement element => element.RetainedDrawingCommands,
            _ => null,
        };
        return commands is { Count: > 0 }
            ? new DrawingGroup { Children = DrawingGroupRecording.Build(commands) }
            : null;
    }

    /// <summary>Gets the union of a visual's local content and transformed descendant bounds.</summary>
    /// <param name="reference">The reference value.</param>
    /// <returns>The computed value.</returns>
    public static Rect3D GetDescendantBounds(Visual3D reference)
    {
        var bounds = GetContentBounds(reference);
        for (var index = 0; index < reference.ChildCount; index++)
        {
            var child = reference.ChildAt(index);
            var childBounds = GetDescendantBounds(child);
            if (child.Transform is { } transform)
            {
                childBounds = transform.TransformBounds(childBounds);
            }

            bounds.Union(childBounds);
        }

        return bounds;
    }

    /// <summary>Gets the local content rectangle and all positioned descendant rectangles.</summary>
    /// <param name="reference">The reference value.</param>
    /// <returns>The computed value.</returns>
    public static Rect GetDescendantBounds(Visual reference)
    {
        return VisualInkBounds.GetInnerBounds(reference);
    }

    /// <summary>Gets the visual's actual owner, including the viewport bridge.</summary>
    /// <param name="reference">The reference value.</param>
    /// <returns>The computed value.</returns>
    public static DependencyObject? GetParent(DependencyObject reference)
    {
        ArgumentNullException.ThrowIfNull(reference);
        reference.VerifyAccess();
        return SceneTree.Parent(reference);
    }

    /// <summary>Enumerates ray/mesh intersections nearest first using synchronous managed geometry.</summary>
    /// <param name="reference">The reference value.</param>
    /// <param name="filterCallback">The filter callback value.</param>
    /// <param name="resultCallback">The result callback value.</param>
    /// <param name="hitTestParameters">The hit test parameters value.</param>
    public static void HitTest(Visual3D reference, HitTestFilterCallback? filterCallback, HitTestResultCallback resultCallback, HitTestParameters3D hitTestParameters)
    {
        ArgumentNullException.ThrowIfNull(reference);
        ArgumentNullException.ThrowIfNull(resultCallback);
        ArgumentNullException.ThrowIfNull(hitTestParameters);
        if (hitTestParameters is not RayHitTestParameters ray)
        {
            throw new NotSupportedException("Only ray hit-test parameters are supported.");
        }

        SceneHitTester.Deliver(SceneHitTester.Query(reference, ray, filterCallback), resultCallback);
    }

    /// <summary>Enumerates point intersections in painter order, including camera-projected mesh results.</summary>
    /// <param name="reference">The reference value.</param>
    /// <param name="filterCallback">The filter callback value.</param>
    /// <param name="resultCallback">The result callback value.</param>
    /// <param name="hitTestParameters">The hit test parameters value.</param>
    public static void HitTest(Visual reference, HitTestFilterCallback? filterCallback, HitTestResultCallback resultCallback, HitTestParameters hitTestParameters)
    {
        ArgumentNullException.ThrowIfNull(reference);
        ArgumentNullException.ThrowIfNull(resultCallback);
        ArgumentNullException.ThrowIfNull(hitTestParameters);
        if (hitTestParameters is GeometryHitTestParameters geometry)
        {
            var query = geometry.HitGeometry;
            if (!HasKnownEmptyHitTestSubtree(reference))
            {
                _ = HitTestGeometry(reference, query, filterCallback, resultCallback);
            }

            return;
        }

        if (hitTestParameters is not PointHitTestParameters point)
        {
            throw new NotSupportedException("Only point and geometry hit-test parameters are supported for two-dimensional visuals.");
        }

        if (HasKnownEmptyHitTestSubtree(reference))
        {
            return;
        }

        _ = HitTestPoint(reference, point.HitPoint, filterCallback, resultCallback);
    }

    /// <summary>Returns the topmost point intersection.</summary>
    /// <param name="reference">The reference value.</param>
    /// <param name="point">The point to transform.</param>
    /// <returns>The computed value.</returns>
    public static HitTestResult? HitTest(Visual reference, Point point)
    {
        HitTestResult? result = null;
        HitTest(
            reference,
            null,
            candidate =>
            {
                result = candidate;
                return HitTestResultBehavior.Stop;
            },
            new PointHitTestParameters(point));
        return result;
    }

    /// <summary>Checks whether the entire query root has empty retained bounds before invoking callbacks.</summary>
    /// <param name="root">The visual in whose local coordinates the query begins.</param>
    /// <returns>Whether every node has known empty content.</returns>
    private static bool HasKnownEmptyHitTestSubtree(Visual root)
    {
        if (GetKnownEmptyVisualChildren(root) is not { } rootChildren)
        {
            return false;
        }

        if (rootChildren.Count == 0)
        {
            return true;
        }

        HashSet<Visual> visited = [with(comparer: ReferenceEqualityComparer.Instance), root];
        Stack<VisualCollection> pending = new();
        pending.Push(rootChildren);
        while (pending.TryPop(out var children))
        {
            var count = children.Count;
            for (var index = 0; index < count; index++)
            {
                if (children[index] is not { } child)
                {
                    continue;
                }

                if (!visited.Add(child) || GetKnownEmptyVisualChildren(child) is not { } childChildren)
                {
                    return false;
                }

                pending.Push(childChildren);
            }
        }

        return true;
    }

    /// <summary>Reads the declared slots of a built-in visual with provably empty local drawing.</summary>
    /// <param name="visual">The candidate node.</param>
    /// <returns>The built-in collection, or null if local content cannot be proven empty.</returns>
    private static VisualCollection? GetKnownEmptyVisualChildren(Visual visual)
    {
        if (visual is not ContainerVisual container || !visual.CheckAccess())
        {
            return null;
        }

        // The recorder publishes a command array. Unknown storage and derived rendering can have content.
        var type = visual.GetType();
        return type == typeof(ContainerVisual) ||
            (type == typeof(DrawingVisual) && ((DrawingVisual)visual).RetainedDrawingCommands is DrawCommand[] { Length: 0 })
            ? container.Children
            : null;
    }

    /// <summary>Visits declared two-dimensional children in painter order.</summary>
    /// <param name="visual">The parent visual.</param>
    /// <param name="point">The parent-local point.</param>
    /// <param name="filter">The optional traversal filter.</param>
    /// <param name="callback">The result consumer.</param>
    /// <returns>Whether traversal should continue.</returns>
    private static bool HitTestChildren(Visual visual, Point point, HitTestFilterCallback? filter, HitTestResultCallback callback)
    {
        for (var index = visual.DeclaredVisualChildrenCount - 1; index >= 0; index--)
        {
            var child = visual.DeclaredVisualChild(index);
            if (child is null)
            {
                continue;
            }

            var childPoint = new Point(point.X - child.Bounds.X, point.Y - child.Bounds.Y);
            if (child.LocalTransform is { } transform &&
                (transform.Inverse is not { } inverse || !inverse.TryTransform(childPoint, out childPoint)))
            {
                continue;
            }

            if (!HitTestPoint(child, childPoint, filter, callback))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Traverses a visible node and applies its synchronous hit-test filter.</summary>
    /// <param name="visual">The node being visited.</param>
    /// <param name="point">The point in local coordinates.</param>
    /// <param name="filter">The optional traversal filter.</param>
    /// <param name="callback">The result consumer.</param>
    /// <returns>Whether traversal should continue.</returns>
    private static bool HitTestPoint(Visual visual, Point point, HitTestFilterCallback? filter, HitTestResultCallback callback)
    {
        visual.VerifyAccess();
        if (IsPointClipped(visual, point))
        {
            return true;
        }

        var behavior = filter?.Invoke(visual) ?? HitTestFilterBehavior.Continue;
        return behavior switch
        {
            HitTestFilterBehavior.Stop => false,
            HitTestFilterBehavior.ContinueSkipSelfAndChildren => true,
            HitTestFilterBehavior.ContinueSkipSelf => HitTestChildren(visual, point, filter, callback),
            HitTestFilterBehavior.ContinueSkipChildren => HitTestSelf(visual, point, filter, callback),
            _ => HitTestChildren(visual, point, filter, callback) && HitTestSelf(visual, point, filter, callback),
        };
    }

    /// <summary>Reports a node's projected scene or two-dimensional local hit.</summary>
    /// <param name="visual">The candidate visual.</param>
    /// <param name="point">The local point.</param>
    /// <param name="filter">The scene traversal filter.</param>
    /// <param name="callback">The result consumer.</param>
    /// <returns>Whether traversal should continue.</returns>
    private static bool HitTestSelf(Visual visual, Point point, HitTestFilterCallback? filter, HitTestResultCallback callback)
    {
        return visual switch
        {
            Viewport3DVisual viewport => HitTestViewport(viewport, point, filter, callback),
            UIElement => !new Rect(0, 0, visual.Bounds.Width, visual.Bounds.Height).Contains(point) || callback(new PointHitTestResult(visual, point)) != HitTestResultBehavior.Stop,
            _ => visual.HitTestContent(new PointHitTestParameters(point)) is not { } hit || callback(hit) != HitTestResultBehavior.Stop,
        };
    }

    /// <summary>Traverses a geometry query in each visual's local coordinate system.</summary>
    /// <param name="visual">The current visual.</param>
    /// <param name="geometry">The local query region.</param>
    /// <param name="filter">The optional subtree filter.</param>
    /// <param name="callback">The result consumer.</param>
    /// <returns>Whether traversal should continue.</returns>
    private static bool HitTestGeometry(Visual visual, Geometry geometry, HitTestFilterCallback? filter, HitTestResultCallback callback)
    {
        visual.VerifyAccess();
        if (visual is UIElement { Visibility: not Visibility.Visible })
        {
            return true;
        }

        if (geometry.IsEmpty() || IsGeometryClipped(visual, geometry))
        {
            return true;
        }

        if (visual is Viewport3DVisual viewport && !viewport.GetGeometryHitTestBounds().IntersectsWith(geometry.Bounds))
        {
            return true;
        }

        var behavior = filter?.Invoke(visual) ?? HitTestFilterBehavior.Continue;
        return behavior switch
        {
            HitTestFilterBehavior.Stop => false,
            HitTestFilterBehavior.ContinueSkipSelfAndChildren => true,
            HitTestFilterBehavior.ContinueSkipSelf => HitTestGeometryChildren(visual, geometry, filter, callback),
            HitTestFilterBehavior.ContinueSkipChildren => HitTestGeometrySelf(visual, geometry, callback),
            _ => HitTestGeometryChildren(visual, geometry, filter, callback) && HitTestGeometrySelf(visual, geometry, callback),
        };
    }

    /// <summary>Prunes a query excluded by the visual's retained clips without changing its classification region.</summary>
    /// <param name="visual">The visual supplying local clips.</param>
    /// <param name="geometry">The local query geometry.</param>
    /// <returns>Whether clipping excludes the entire query.</returns>
    private static bool IsGeometryClipped(Visual visual, Geometry geometry) =>
        visual.VisualClip is { } clip && clip.FillContainsWithDetail(geometry) == IntersectionDetail.Empty;

    /// <summary>Delivers one local geometry result through the protected virtual dispatch.</summary>
    /// <param name="visual">The current visual.</param>
    /// <param name="geometry">The local query region.</param>
    /// <param name="callback">The result consumer.</param>
    /// <returns>Whether traversal should continue.</returns>
    private static bool HitTestGeometrySelf(Visual visual, Geometry geometry, HitTestResultCallback callback) =>
        visual.HitTestContent(new GeometryHitTestParameters(geometry)) is not { } hit || callback(hit) != HitTestResultBehavior.Stop;

    /// <summary>Maps a query geometry into children in foremost-first order.</summary>
    /// <param name="visual">The parent visual.</param>
    /// <param name="geometry">The parent-local query.</param>
    /// <param name="filter">The optional subtree filter.</param>
    /// <param name="callback">The result consumer.</param>
    /// <returns>Whether traversal should continue.</returns>
    private static bool HitTestGeometryChildren(Visual visual, Geometry geometry, HitTestFilterCallback? filter, HitTestResultCallback callback)
    {
        for (var index = visual.DeclaredVisualChildrenCount - 1; index >= 0; index--)
        {
            var child = visual.DeclaredVisualChild(index);
            if (child is null)
            {
                continue;
            }

            var matrix = Matrix.Identity;
            matrix.Translate(-child.Bounds.X, -child.Bounds.Y);
            if (child.LocalTransform is { } transform)
            {
                var inverse = transform.Value;
                if (!inverse.HasInverse)
                {
                    continue;
                }

                inverse.Invert();
                matrix *= inverse;
            }

            var local = new GeometryGroup { Transform = new MatrixTransform(matrix), Children = new() { geometry } };
            if (!HitTestGeometry(child, local, filter, callback))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Reports synchronous camera-projected managed mesh intersections.</summary>
    /// <param name="viewport">The owning viewport.</param>
    /// <param name="point">The local point.</param>
    /// <param name="filter">The scene traversal filter.</param>
    /// <param name="callback">The result consumer.</param>
    /// <returns>Whether traversal should continue.</returns>
    private static bool HitTestViewport(Viewport3DVisual viewport, Point point, HitTestFilterCallback? filter, HitTestResultCallback callback)
    {
        if (!SceneHitTester.TryCreateRay(viewport, point, out var ray))
        {
            return true;
        }

        foreach (var result in SceneHitTester.Query(viewport, ray, filter))
        {
            if (callback(result) == HitTestResultBehavior.Stop)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Tests visibility and local clipping before descending into a node.</summary>
    /// <param name="visual">The visual being visited.</param>
    /// <param name="point">The local point.</param>
    /// <returns>Whether the node and its descendants should be skipped.</returns>
    private static bool IsPointClipped(Visual visual, Point point) =>
        visual is UIElement { Visibility: not Visibility.Visible } ||
        (visual.VisualClip is { } clip && !clip.FillContains(point));
}
