// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;

namespace System.Windows.Media;

/// <summary>Traverses the actual two-dimensional and three-dimensional visual tree.</summary>
public static class VisualTreeHelper
{
    /// <summary>WPF's normalized bounds for a child with an indeterminate outer position.</summary>
    private static readonly Rect IndeterminateHitTestBounds = new(
        double.NegativeInfinity,
        double.NegativeInfinity,
        double.PositiveInfinity,
        double.PositiveInfinity);

    /// <summary>Prevents retained visual writes and nested hit testing while resource checks run.</summary>
    [ThreadStatic]
    private static bool _isPrecomputingEmptyBounds;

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
        VerifyEmptyPrecomputeInactive();
        return reference.Model?.Bounds ?? Rect3D.Empty;
    }

    /// <summary>Gets the local two-dimensional content rectangle.</summary>
    /// <param name="reference">The reference value.</param>
    /// <returns>The computed value.</returns>
    public static Rect GetContentBounds(Visual reference)
    {
        ArgumentNullException.ThrowIfNull(reference);
        reference.VerifyAccess();
        VerifyEmptyPrecomputeInactive();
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
        ArgumentNullException.ThrowIfNull(reference);
        reference.VerifyAccess();
        VerifyEmptyPrecomputeInactive();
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
        VerifyEmptyPrecomputeInactive();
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
        VerifyEmptyPrecomputeInactive();
        if (hitTestParameters is GeometryHitTestParameters geometry)
        {
            if (TryPrecomputeEmptyHitTestSubtree(reference, out var useDrawingBounds))
            {
                return;
            }

            var query = geometry.HitGeometry;
            if (!TryGetRectangleHitTestBounds(reference, out var bounds) || !AreDisjoint(bounds, query.Bounds))
            {
                _ = HitTestGeometry(reference, query, FilterPrecomputedDrawingSubtrees(reference, filterCallback, useDrawingBounds), resultCallback);
            }

            return;
        }

        if (hitTestParameters is not PointHitTestParameters point)
        {
            throw new NotSupportedException("Only point and geometry hit-test parameters are supported for two-dimensional visuals.");
        }

        var hitPoint = point.HitPoint;
        if (TryPrecomputeEmptyHitTestSubtree(reference, out var usePointDrawingBounds) || IsPointOutsideRectangleBounds(reference, hitPoint))
        {
            return;
        }

        _ = HitTestPoint(reference, hitPoint, FilterPrecomputedDrawingSubtrees(reference, filterCallback, usePointDrawingBounds), resultCallback);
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

    /// <summary>Rejects reentrant visual writes or hit tests during bounds precomputation.</summary>
    internal static void VerifyEmptyPrecomputeInactive()
    {
        if (!_isPrecomputingEmptyBounds)
        {
            return;
        }

        throw new InvalidOperationException("The visual tree is read-only during bounds precomputation.");
    }

    /// <summary>Skips subtrees whose drawing was still empty when their bounds were checked.</summary>
    /// <param name="root">The visual whose bounds apply to this query.</param>
    /// <param name="filter">The caller's filter.</param>
    /// <param name="useDrawingBounds">Whether precompute has recorded subtree visibility.</param>
    /// <returns>The filter used for this traversal.</returns>
    private static HitTestFilterCallback? FilterPrecomputedDrawingSubtrees(
        Visual root,
        HitTestFilterCallback? filter,
        bool useDrawingBounds)
    {
        if (!useDrawingBounds)
        {
            return filter;
        }

        return target => target is Visual visual && HasPrecomputedEmptyDrawingBounds(root, visual)
            ? HitTestFilterBehavior.ContinueSkipSelfAndChildren
            : filter?.Invoke(target) ?? HitTestFilterBehavior.Continue;
    }

    /// <summary>Uses a node's cached bounds unless an ancestor was refreshed by ordinary traversal.</summary>
    /// <param name="root">The visual whose bounds apply to this query.</param>
    /// <param name="visual">The candidate node.</param>
    /// <returns>Whether the current drawing snapshot excludes the subtree.</returns>
    private static bool HasPrecomputedEmptyDrawingBounds(Visual root, Visual visual)
    {
        if (visual.PrecomputedDrawingSubtreeHasContent != false)
        {
            return false;
        }

        for (var parent = visual.VisualParent; parent is not null && !ReferenceEquals(parent, root); parent = parent.VisualParent)
        {
            if (parent.PrecomputedDrawingSubtreeHasContent is null)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Precomputes resource bounds before rejecting a known empty query root.</summary>
    /// <param name="root">The visual in whose local coordinates the query begins.</param>
    /// <param name="useDrawingBounds">Whether precompute has recorded subtree visibility.</param>
    /// <returns>Whether the subtree has known empty bounds.</returns>
    private static bool TryPrecomputeEmptyHitTestSubtree(Visual root, out bool useDrawingBounds)
    {
        root.VerifyAccess();
        if (!root.IsEmptyPrecomputeDirty && root.PrecomputedDrawingSubtreeHasContent is { } hasDrawing)
        {
            useDrawingBounds = hasDrawing;
            return !hasDrawing;
        }

        useDrawingBounds = false;
        if (!TryAdmitPrecomputeHitTestSubtree(root))
        {
            root.PrecomputedDrawingSubtreeHasContent = null;
            return false;
        }

        using var processing = Threading.Dispatcher.CurrentDispatcher.DisableProcessing();
        _isPrecomputingEmptyBounds = true;
        try
        {
            useDrawingBounds = PrecomputeEmptyBounds((ContainerVisual)root);
            return !useDrawingBounds;
        }
        finally
        {
            _isPrecomputingEmptyBounds = false;
        }
    }

    /// <summary>Checks outer resources after walking each dirty node's children in declared order.</summary>
    /// <param name="root">The dirty root of a proven empty subtree.</param>
    /// <returns>Whether the subtree acquired drawing before its bounds check.</returns>
    private static bool PrecomputeEmptyBounds(ContainerVisual root)
    {
        Stack<(ContainerVisual Visual, int Index, bool HasDrawing)> ancestors = new();
        var visual = root;
        var index = 0;
        var hasDrawing = GetKnownVisualCommands(root) is { Length: > 0 };
        while (true)
        {
            if (visual.IsEmptyPrecomputeDirty &&
                GetNextDeclaredChild(visual.Children, ref index) is { } child)
            {
                ancestors.Push((visual, index, hasDrawing));
                (visual, index, hasDrawing) = ((ContainerVisual)child, 0, GetKnownVisualCommands(child) is { Length: > 0 });
                continue;
            }

            // Clearing the inner state here means an outer-resource failure leaves
            // this node clean while its still-dirty parent can retry the outer check.
            hasDrawing = CompleteEmptyInnerBounds(visual, hasDrawing);
            _ = visual.VisualClip?.Bounds;
            if (visual.LocalTransform is { IsIdentity: false } transform)
            {
                _ = transform.Value;
            }

            if (!ancestors.TryPop(out var parent))
            {
                return hasDrawing;
            }

            (visual, index, hasDrawing) = (parent.Visual, parent.Index, parent.HasDrawing || hasDrawing);
        }
    }

    /// <summary>Publishes newly computed inner bounds or reuses a clean node's previous bounds.</summary>
    /// <param name="visual">The node whose inner bounds are ready.</param>
    /// <param name="hasDrawing">Whether the inner bounds include published drawing.</param>
    /// <returns>Whether the resulting inner bounds include drawing.</returns>
    private static bool CompleteEmptyInnerBounds(Visual visual, bool hasDrawing)
    {
        if (!visual.IsEmptyPrecomputeDirty)
        {
            return visual.PrecomputedDrawingSubtreeHasContent ?? hasDrawing;
        }

        visual.PrecomputedDrawingSubtreeHasContent = hasDrawing;
        visual.IsEmptyPrecomputeDirty = false;
        return hasDrawing;
    }

    /// <summary>Admits a supported subtree before the bounds walk invokes any callbacks.</summary>
    /// <param name="root">The visual in whose local coordinates the query begins.</param>
    /// <returns>Whether every node has supported retained content.</returns>
    private static bool TryAdmitPrecomputeHitTestSubtree(Visual root)
    {
        var allowDrawing = root.IsAdmittedToEmptyPrecompute;
        if (GetPrecomputeVisualChildren(root, allowDrawing) is not { } rootChildren)
        {
            return false;
        }

        if (rootChildren.Count == 0)
        {
            root.IsAdmittedToEmptyPrecompute = true;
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

                if (!visited.Add(child) || GetPrecomputeVisualChildren(child, allowDrawing) is not { } childChildren)
                {
                    return false;
                }

                pending.Push(childChildren);
            }
        }

        // A callback can publish to an as-yet unvisited node and throw. Remember
        // the proven closure so a direct query of any interrupted node can retry.
        foreach (var visual in visited)
        {
            visual.IsAdmittedToEmptyPrecompute = true;
        }

        return true;
    }

    /// <summary>Reads declared slots for a built-in visual with supported drawing.</summary>
    /// <param name="visual">The candidate node.</param>
    /// <param name="allowDrawing">Whether the query root admits previously proven drawing nodes.</param>
    /// <returns>The built-in collection, or null if the local drawing is unsupported.</returns>
    private static VisualCollection? GetPrecomputeVisualChildren(Visual visual, bool allowDrawing)
    {
        return GetKnownVisualCommands(visual) is { } commands &&
            (commands.Length == 0 || (allowDrawing && visual.IsAdmittedToEmptyPrecompute))
            ? ((ContainerVisual)visual).Children
            : null;
    }

    /// <summary>Reads only the known storage of exact built-in visuals on their owner thread.</summary>
    /// <param name="visual">The candidate node.</param>
    /// <returns>The retained array, or null if the content is unknown.</returns>
    private static DrawCommand[]? GetKnownVisualCommands(Visual visual)
    {
        if (visual is not ContainerVisual || !visual.CheckAccess())
        {
            return null;
        }

        var type = visual.GetType();
        if (type == typeof(ContainerVisual))
        {
            return [];
        }

        // The recorder publishes a command array. Unknown storage and derived rendering can have content.
        return type == typeof(DrawingVisual)
            ? ((DrawingVisual)visual).RetainedDrawingCommands as DrawCommand[]
            : null;
    }

    /// <summary>Checks whether known root bounds exclude a finite point before traversal.</summary>
    /// <param name="root">The visual in whose local coordinates the query begins.</param>
    /// <param name="point">The point to test.</param>
    /// <returns>Whether the point is outside known bounds.</returns>
    private static bool IsPointOutsideRectangleBounds(Visual root, Point point) =>
        double.IsFinite(point.X) && double.IsFinite(point.Y) &&
        TryGetRectangleHitTestBounds(root, out var bounds) && !bounds.Contains(point);

    /// <summary>Computes root-local hit bounds for a tree of plain retained rectangles.</summary>
    /// <param name="root">The visual in whose local coordinates the query begins.</param>
    /// <param name="bounds">The root-local subtree bounds.</param>
    /// <returns>Whether the bounds can be computed without invoking rendering or callbacks.</returns>
    private static bool TryGetRectangleHitTestBounds(Visual root, out Rect bounds)
    {
        if (!TryGetLocalRectangleBounds(root, isRoot: true, out var children, out bounds, out var clipBounds))
        {
            return false;
        }

        if (children.Count == 0)
        {
            return true;
        }

        HashSet<Visual> visited = [with(comparer: ReferenceEqualityComparer.Instance), root];
        Stack<(Visual Visual, VisualCollection Children, int Index, Rect Bounds, Rect? ClipBounds)> ancestors = new();
        var visual = root;
        var index = 0;
        while (true)
        {
            if (GetNextDeclaredChild(children, ref index) is { } child)
            {
                if (!visited.Add(child) ||
                    !TryGetLocalRectangleBounds(child, isRoot: false, out var childChildren, out var childBounds, out var childClipBounds))
                {
                    return false;
                }

                ancestors.Push((visual, children, index, bounds, clipBounds));
                (visual, children, index, bounds, clipBounds) = (child, childChildren, 0, childBounds, childClipBounds);
                continue;
            }

            if (!ancestors.TryPop(out var parent))
            {
                return true;
            }

            if (!TryUnionChildBounds(ref parent.Bounds, bounds, visual, clipBounds))
            {
                return false;
            }

            (visual, children, index, bounds, clipBounds) = parent;
        }
    }

    /// <summary>Recognizes child rectangle clips with stable local bounds.</summary>
    /// <param name="clip">The visual clip, if present.</param>
    /// <param name="isRoot">Whether the visual is the hit-test root.</param>
    /// <param name="bounds">The finite clip bounds, or null for an unclipped child.</param>
    /// <returns>Whether the child clip is supported.</returns>
    private static bool TryGetRectangleClipBounds(Geometry? clip, bool isRoot, out Rect? bounds)
    {
        bounds = null;
        if (clip is null)
        {
            return true;
        }

        // A query against the root must still test its actual clip.
        if (isRoot || clip is not RectangleGeometry { IsFrozen: true } rectangle ||
            rectangle.Transform is not (null or MatrixTransform { IsFrozen: true, Matrix.IsIdentity: true }))
        {
            return false;
        }

        var rect = rectangle.Rect;
        bounds = rect;
        return HasFiniteBounds(rect);
    }

    /// <summary>Applies the local clip, transform, and offset before merging the child into its parent.</summary>
    /// <param name="parent">The parent bounds to update.</param>
    /// <param name="child">The child-local subtree bounds.</param>
    /// <param name="visual">The child visual whose placement is applied.</param>
    /// <param name="clipBounds">The finite clip bounds, if present.</param>
    /// <returns>Whether clipping and placement produced supported bounds.</returns>
    private static bool TryUnionChildBounds(ref Rect parent, Rect child, Visual visual, Rect? clipBounds)
    {
        if (clipBounds is { } clip)
        {
            // WPF's normalized NaN bounds have NaN far edges, so Rect.Intersect also makes those empty.
            child.Intersect(clip);
            if (!child.IsEmpty && !HasFiniteBounds(child))
            {
                return false;
            }
        }

        if (visual.LocalTransform is MatrixTransform matrixTransform)
        {
            child = matrixTransform.Matrix.TransformVisualBounds(child);
        }

        return TryUnionTranslatedBounds(ref parent, child, visual.VisualOffset);
    }

    /// <summary>Advances past any empty slots to the next declared child.</summary>
    /// <param name="children">The declared slots.</param>
    /// <param name="index">The next slot to inspect.</param>
    /// <returns>The next child, or null if all slots have been examined.</returns>
    private static Visual? GetNextDeclaredChild(VisualCollection children, ref int index)
    {
        while (index < children.Count)
        {
            var child = children[index];
            index++;
            if (child is not null)
            {
                return child;
            }
        }

        return null;
    }

    /// <summary>Translates a completed child subtree before merging it into its parent.</summary>
    /// <param name="parent">The parent bounds to update.</param>
    /// <param name="child">The child-local bounds.</param>
    /// <param name="offset">The child offset from its parent.</param>
    /// <returns>Whether the offset and result are supported.</returns>
    private static bool TryUnionTranslatedBounds(ref Rect parent, Rect child, Vector offset)
    {
        if (child.IsEmpty)
        {
            return true;
        }

        if (double.IsInfinity(offset.X) || double.IsInfinity(offset.Y))
        {
            return false;
        }

        child.Offset(offset);
        child = NormalizeIndeterminateHitTestBounds(child);
        if (child != IndeterminateHitTestBounds && !HasFiniteBounds(child))
        {
            return false;
        }

        parent.Union(child);
        return parent == IndeterminateHitTestBounds || HasFiniteBounds(parent);
    }

    /// <summary>Normalizes NaN bounds so they contain finite points but reject geometry intersections.</summary>
    /// <param name="bounds">The candidate child bounds in parent coordinates.</param>
    /// <returns>The normalized sentinel or the original bounds.</returns>
    private static Rect NormalizeIndeterminateHitTestBounds(Rect bounds) =>
        double.IsNaN(bounds.X) || double.IsNaN(bounds.Y) || double.IsNaN(bounds.Width) || double.IsNaN(bounds.Height)
            ? IndeterminateHitTestBounds
            : bounds;

    /// <summary>Recognizes plain filled rectangles without reading their brushes or any virtual drawing methods.</summary>
    /// <param name="visual">The candidate node.</param>
    /// <param name="isRoot">Whether the visual is the hit-test root.</param>
    /// <param name="children">The collection of declared children.</param>
    /// <param name="bounds">The union of the local rectangles.</param>
    /// <param name="clipBounds">The finite clip bounds, if present.</param>
    /// <returns>Whether the node has supported bounds.</returns>
    private static bool TryGetLocalRectangleBounds(
        Visual visual,
        bool isRoot,
        [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out VisualCollection? children,
        out Rect bounds,
        out Rect? clipBounds)
    {
        children = null;
        bounds = Rect.Empty;
        clipBounds = null;
        if (GetKnownVisualCommands(visual) is not { } commands || !HasSupportedVisualTransform(visual.LocalTransform, isRoot) ||
            !TryGetRectangleClipBounds(visual.VisualClip, isRoot, out clipBounds))
        {
            return false;
        }

        foreach (var command in commands)
        {
            if (command is not RectangleDrawCommand { Brush: not null, Pen: null, RadiusX: 0, RadiusY: 0 } rectangle ||
                rectangle.Rect.Width <= 0 || rectangle.Rect.Height <= 0 || !HasFiniteBounds(rectangle.Rect))
            {
                return false;
            }

            bounds.Union(rectangle.Rect);
            if (!HasFiniteBounds(bounds))
            {
                return false;
            }
        }

        children = ((ContainerVisual)visual).Children;
        return true;
    }

    /// <summary>Recognizes transforms whose values the bounds walk can read without invoking user code.</summary>
    /// <param name="transform">The visual transform, if present.</param>
    /// <param name="isRoot">Whether the visual is the hit-test root.</param>
    /// <returns>Whether the transform is supported at this position in the tree.</returns>
    private static bool HasSupportedVisualTransform(Transform? transform, bool isRoot) =>
        transform is null || (!isRoot && transform is MatrixTransform { IsFrozen: true });

    /// <summary>Checks for disjoint bounds while retaining inclusive edge intersections.</summary>
    /// <param name="bounds">The root-local subtree bounds.</param>
    /// <param name="queryBounds">The bounds of the frozen query geometry.</param>
    /// <returns>Whether finite geometry bounds establish that the query is outside the subtree.</returns>
    private static bool AreDisjoint(Rect bounds, Rect queryBounds) =>
        HasFiniteBounds(queryBounds) && !bounds.IntersectsWith(queryBounds);

    /// <summary>Checks that both the stored values and computed far edges are finite.</summary>
    /// <param name="bounds">The candidate rectangle.</param>
    /// <returns>Whether the rectangle can be used for bounds rejection.</returns>
    private static bool HasFiniteBounds(Rect bounds) =>
        double.IsFinite(bounds.Left) && double.IsFinite(bounds.Top) &&
        double.IsFinite(bounds.Right) && double.IsFinite(bounds.Bottom);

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
