// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;

namespace System.Windows.Media;

/// <summary>Traverses the actual two-dimensional and three-dimensional visual tree.</summary>
public static class VisualTreeHelper
{
    /// <summary>WPF's normalized bounds for an indeterminate rectangle.</summary>
    private static readonly Rect IndeterminateHitTestBounds = new(
        double.NegativeInfinity,
        double.NegativeInfinity,
        double.PositiveInfinity,
        double.PositiveInfinity);

    /// <summary>The active legacy bounds root, which prevents visual writes and nested hit tests.</summary>
    [ThreadStatic]
    private static Visual? _emptyPrecomputeRoot;

    /// <summary>Tracks bounds invalidations caused by resource callbacks in the active legacy walk.</summary>
    [ThreadStatic]
    private static bool _wasInvalidatedDuringPrecompute;

    /// <summary>Tracks whether a nested query may refresh an active rectangle traversal's cached bounds.</summary>
    [ThreadStatic]
    private static bool _isRectangleBoundsTraversalActive;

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

    /// <summary>Gets the bitmap effect input retained by a visual.</summary>
    /// <param name="reference">The visual to read.</param>
    /// <returns>The retained input, or null.</returns>
#nullable disable annotations
    [Obsolete("BitmapEffects are deprecated and no longer function. Consider using Effects where appropriate instead.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2310", Justification = "The pinned WPF VisualTreeHelper contract requires this obsolete method.")]
    public static Effects.BitmapEffectInput GetBitmapEffectInput(Visual reference)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(reference);
        return reference.VisualBitmapEffectInput;
    }

    /// <summary>Gets the bitmap effect retained by a visual.</summary>
    /// <param name="reference">The visual to read.</param>
    /// <returns>The retained effect, or null.</returns>
#nullable disable annotations
    [Obsolete("BitmapEffects are deprecated and no longer function. Consider using Effects where appropriate instead.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2310", Justification = "The pinned WPF VisualTreeHelper contract requires this obsolete method.")]
    public static Effects.BitmapEffect GetBitmapEffect(Visual reference)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(reference);
        return reference.VisualBitmapEffect;
    }

    /// <summary>Gets the bitmap cache mode retained by a visual.</summary>
    /// <param name="reference">The visual to read.</param>
    /// <returns>The retained cache mode, or null.</returns>
#nullable disable annotations
    public static CacheMode GetCacheMode(Visual reference)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(reference);
        return reference.VisualCacheMode;
    }

    /// <summary>Gets the DPI scale of the visual's root.</summary>
    /// <param name="visual">The visual to read.</param>
    /// <returns>The root DPI scale, or the default scale when none was set.</returns>
    public static DpiScale GetDpi(Visual visual)
    {
        ArgumentNullException.ThrowIfNull(visual);
        visual.VerifyAccess();
        var current = visual;
        while (GetParent(current) is Visual parent)
        {
            current = parent;
        }

        return current.RootDpi;
    }

    /// <summary>Sets the DPI scale of a root visual.</summary>
    /// <param name="visual">The root visual.</param>
    /// <param name="dpiInfo">The DPI scale to apply.</param>
    public static void SetRootDpi(Visual visual, DpiScale dpiInfo)
    {
        ArgumentNullException.ThrowIfNull(visual);
        visual.VerifyAccess();
        var old = visual.RootDpi;
        visual.RootDpi = dpiInfo;
        if (old.Equals(dpiInfo))
        {
            return;
        }

        visual.RaiseDpiChanged(old, dpiInfo);
    }

    /// <summary>Gets the edge mode retained by a visual.</summary>
    /// <param name="reference">The visual to read.</param>
    /// <returns>The edge mode.</returns>
    public static EdgeMode GetEdgeMode(Visual reference)
    {
        ArgumentNullException.ThrowIfNull(reference);
        return reference.VisualEdgeMode;
    }

    /// <summary>Gets the effect retained by a visual.</summary>
    /// <param name="reference">The visual to read.</param>
    /// <returns>The retained effect, or null.</returns>
#nullable disable annotations
    public static Effects.Effect GetEffect(Visual reference)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(reference);
        return reference.VisualEffect;
    }

    /// <summary>Gets the opacity retained by a visual.</summary>
    /// <param name="reference">The visual to read.</param>
    /// <returns>The opacity.</returns>
    public static double GetOpacity(Visual reference)
    {
        ArgumentNullException.ThrowIfNull(reference);
        return reference.VisualOpacity;
    }

    /// <summary>Gets the horizontal snapping guidelines retained by a visual.</summary>
    /// <param name="reference">The visual to read.</param>
    /// <returns>The guidelines, or null.</returns>
#nullable disable annotations
    public static DoubleCollection GetXSnappingGuidelines(Visual reference)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(reference);
        return reference.VisualXSnappingGuidelines;
    }

    /// <summary>Gets the vertical snapping guidelines retained by a visual.</summary>
    /// <param name="reference">The visual to read.</param>
    /// <returns>The guidelines, or null.</returns>
#nullable disable annotations
    public static DoubleCollection GetYSnappingGuidelines(Visual reference)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(reference);
        return reference.VisualYSnappingGuidelines;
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
            HitTestGeometryRoot(reference, geometry, filterCallback, resultCallback);
            return;
        }

        if (hitTestParameters is not PointHitTestParameters point)
        {
            throw new NotSupportedException("Only point and geometry hit-test parameters are supported for two-dimensional visuals.");
        }

        HitTestPointRoot(reference, point.HitPoint, filterCallback, resultCallback);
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
        if (_emptyPrecomputeRoot is null)
        {
            return;
        }

        throw new InvalidOperationException("The visual tree is read-only during bounds precomputation.");
    }

    /// <summary>Records a retained change that may leave an already visited descendant dirty.</summary>
    /// <param name="visual">The visual whose bounds changed.</param>
    internal static void RecordPrecomputeInvalidation(Visual visual)
    {
        if (_emptyPrecomputeRoot is not { } root || _wasInvalidatedDuringPrecompute)
        {
            return;
        }

        for (Visual? ancestor = visual; ancestor is not null; ancestor = ancestor.ParentVisual)
        {
            if (ReferenceEquals(ancestor, root))
            {
                _wasInvalidatedDuringPrecompute = true;
                return;
            }
        }
    }

    /// <summary>Precomputes retained bounds and traverses a point query.</summary>
    /// <param name="reference">The visual in whose local coordinates the query starts.</param>
    /// <param name="hitPoint">The point in root coordinates.</param>
    /// <param name="filterCallback">The optional traversal filter.</param>
    /// <param name="resultCallback">The result consumer.</param>
    private static void HitTestPointRoot(Visual reference, Point hitPoint, HitTestFilterCallback? filterCallback, HitTestResultCallback resultCallback)
    {
        var isPointEmpty = TryPrecomputeEmptyHitTestSubtree(reference, out var usePointDrawingBounds);
        var pointBounds = PrecomputeRectanglePointBounds(reference);
        var usePointBounds = pointBounds.HasValue && double.IsFinite(hitPoint.X) && double.IsFinite(hitPoint.Y) &&
            reference.VisualClip is null && reference.LocalTransform is null;
        if (isPointEmpty || (!usePointBounds && IsPointOutsideRectangleBounds(reference, hitPoint)))
        {
            return;
        }

        var filter = usePointBounds ? filterCallback : FilterPrecomputedDrawingSubtrees(reference, filterCallback, usePointDrawingBounds);
        var wasRectangleBoundsTraversalActive = _isRectangleBoundsTraversalActive;
        _isRectangleBoundsTraversalActive |= usePointBounds;
        try
        {
            _ = HitTestPoint(reference, hitPoint, filter, resultCallback, usePointBounds);
        }
        finally
        {
            _isRectangleBoundsTraversalActive = wasRectangleBoundsTraversalActive;
        }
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

        for (var parent = visual.ParentVisual; parent is not null && !ReferenceEquals(parent, root); parent = parent.ParentVisual)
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

        // A plain rectangle walk can reuse its snapshot. An admitted resource walk
        // must still retry a dirty outer resource after a callback publishes ink.
        if (!root.IsAdmittedToEmptyPrecompute && !root.IsPointPrecomputeDirty && root.PrecomputedPointBounds is { } retained)
        {
            return retained.IsEmpty;
        }

        if (!TryAdmitPrecomputeHitTestSubtree(root))
        {
            root.PrecomputedDrawingSubtreeHasContent = null;
            return false;
        }

        using var processing = Threading.Dispatcher.CurrentDispatcher.DisableProcessing();
        _wasInvalidatedDuringPrecompute = false;
        _emptyPrecomputeRoot = root;
        try
        {
            useDrawingBounds = PrecomputeEmptyBounds((ContainerVisual)root);
            return !useDrawingBounds;
        }
        finally
        {
            _emptyPrecomputeRoot = null;
        }
    }

    /// <summary>Checks outer resources after walking each dirty node's children in declared order.</summary>
    /// <param name="root">The dirty root of a proven empty subtree.</param>
    /// <returns>Whether the subtree acquired drawing before its bounds check.</returns>
    private static bool PrecomputeEmptyBounds(ContainerVisual root)
    {
        Stack<(ContainerVisual Visual, int Index, bool HasDrawing, Rect? PointBounds, bool CanRetryPointBounds)> ancestors = new();
        var visual = root;
        var index = 0;
        var (hasDrawing, pointBounds) = ReadPrecomputeDrawing(root);
        var canRetryPointBounds = true;
        while (true)
        {
            if (visual.IsEmptyPrecomputeDirty &&
                GetNextDeclaredChild(visual.Children, ref index) is { } child)
            {
                ancestors.Push((visual, index, hasDrawing, pointBounds, canRetryPointBounds));
                (visual, index) = ((ContainerVisual)child, 0);
                (hasDrawing, pointBounds) = ReadPrecomputeDrawing(visual);
                canRetryPointBounds = true;
                continue;
            }

            // Clearing the inner state here means an outer-resource failure leaves
            // this node clean while its still-dirty parent can retry the outer check.
            hasDrawing = CompleteEmptyInnerBounds(visual, hasDrawing, pointBounds, canRetryPointBounds && !_wasInvalidatedDuringPrecompute);
            _ = visual.VisualClip?.Bounds;
            if (visual.LocalTransform is { IsIdentity: false } transform)
            {
                _ = transform.Value;
            }

            if (!ancestors.TryPop(out var parent))
            {
                return hasDrawing;
            }

            pointBounds = UnionPointChildBounds(parent.PointBounds, visual);
            canRetryPointBounds = parent.CanRetryPointBounds && visual.CanRetryPointPrecompute;
            (visual, index, hasDrawing) = (parent.Visual, parent.Index, parent.HasDrawing || hasDrawing);
        }
    }

    /// <summary>Reads the local drawing at the start of the legacy bounds visit.</summary>
    /// <param name="visual">The visual whose content is being checked.</param>
    /// <returns>The presence of commands and their known local rectangle.</returns>
    private static (bool HasDrawing, Rect? PointBounds) ReadPrecomputeDrawing(Visual visual)
    {
        var commands = GetKnownVisualCommands(visual);
        return (commands is { Length: > 0 }, visual.IsEmptyPrecomputeDirty ? GetRectangleDrawingBounds(commands) : null);
    }

    /// <summary>Publishes newly computed inner bounds or reuses a clean node's previous bounds.</summary>
    /// <param name="visual">The node whose inner bounds are ready.</param>
    /// <param name="hasDrawing">Whether the inner bounds include published drawing.</param>
    /// <param name="pointBounds">The computed point bounds, if known.</param>
    /// <param name="canRetryPointBounds">Whether a future retry can safely reread unknown bounds.</param>
    /// <returns>Whether the resulting inner bounds include drawing.</returns>
    private static bool CompleteEmptyInnerBounds(Visual visual, bool hasDrawing, Rect? pointBounds, bool canRetryPointBounds)
    {
        if (!visual.IsEmptyPrecomputeDirty)
        {
            return visual.PrecomputedDrawingSubtreeHasContent ?? hasDrawing;
        }

        visual.PrecomputedDrawingSubtreeHasContent = hasDrawing;
        visual.IsEmptyPrecomputeDirty = false;
        CompletePointInnerBounds(visual, pointBounds, canRetryPointBounds);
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

    /// <summary>Reads published drawing storage independently of any hit-test override.</summary>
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

        return visual is DrawingVisual drawing
            ? drawing.RetainedDrawingCommands as DrawCommand[]
            : null;
    }

    /// <summary>Checks whether known root bounds exclude a finite point before traversal.</summary>
    /// <param name="root">The visual in whose local coordinates the query begins.</param>
    /// <param name="point">The point to test.</param>
    /// <returns>Whether the point is outside known bounds.</returns>
    private static bool IsPointOutsideRectangleBounds(Visual root, Point point) =>
        double.IsFinite(point.X) && double.IsFinite(point.Y) &&
        TryGetRectangleHitTestBounds(root, out var bounds) && !bounds.Contains(point);

    /// <summary>Refreshes dirty inner bounds using retained drawing commands.</summary>
    /// <param name="root">The visual whose local coordinates the query uses.</param>
    /// <returns>The cached root rectangle, or null when its bounds are unknown.</returns>
    private static Rect? PrecomputeRectanglePointBounds(Visual root)
    {
        if (!root.IsPointPrecomputeDirty && root.PrecomputedPointBounds.HasValue)
        {
            return root.PrecomputedPointBounds;
        }

        Stack<(Visual Visual, VisualCollection Children, int Index, Rect? Bounds, bool CanRetry)> ancestors = new();
        var visual = root;
        var index = 0;
        var children = GetPointPrecomputeChildren(visual, out var bounds);
        var canRetry = true;
        while (true)
        {
            if (children is not null && GetNextDeclaredChild(children, ref index) is { } child)
            {
                ancestors.Push((visual, children, index, bounds, canRetry));
                (visual, index) = (child, 0);
                children = GetPointPrecomputeChildren(visual, out bounds);
                canRetry = true;
                continue;
            }

            if (children is not null)
            {
                CompletePointInnerBounds(visual, bounds, canRetry);
            }

            if (!ancestors.TryPop(out var parent))
            {
                return root.PrecomputedPointBounds;
            }

            bounds = UnionPointChildBounds(parent.Bounds, visual);
            canRetry = parent.CanRetry && visual.CanRetryPointPrecompute;
            (visual, children, index) = (parent.Visual, parent.Children, parent.Index);
        }
    }

    /// <summary>Reads a dirty built-in node without walking through a clean snapshot.</summary>
    /// <param name="visual">The visual to visit.</param>
    /// <param name="bounds">The node's known drawing bounds, if any.</param>
    /// <returns>The slots to walk, if this node needs a supported precompute.</returns>
    private static VisualCollection? GetPointPrecomputeChildren(Visual visual, out Rect? bounds)
    {
        bounds = null;

        // Frozen resources can become eligible without a change notification. Retry an
        // unknown rectangle snapshot, while preserving any clean legacy callback snapshot.
        if (!visual.IsPointPrecomputeDirty && (visual.PrecomputedPointBounds.HasValue || !visual.CanRetryPointPrecompute))
        {
            return null;
        }

        if (GetKnownVisualCommands(visual) is not { } commands)
        {
            return null;
        }

        bounds = GetRectangleDrawingBounds(commands);
        return ((ContainerVisual)visual).Children;
    }

    /// <summary>Retains the inner snapshot before evaluating the node's outer placement.</summary>
    /// <param name="visual">The visual whose inner bounds were computed.</param>
    /// <param name="bounds">The bounds, or null when unknown.</param>
    /// <param name="canRetry">Whether an unknown snapshot can be retried safely.</param>
    private static void CompletePointInnerBounds(Visual visual, Rect? bounds, bool canRetry)
    {
        visual.PrecomputedPointBounds = bounds;
        visual.HasPrecomputedPointBounds = true;
        visual.IsPointPrecomputeDirty = false;
        visual.CanRetryPointPrecompute = canRetry;
    }

    /// <summary>Contributes known child bounds, retaining uncertainty when placement is unsupported.</summary>
    /// <param name="parent">The parent bounds accumulated so far.</param>
    /// <param name="child">The child visual whose inner bounds are ready.</param>
    /// <returns>The updated bounds, or null when unknown.</returns>
    private static Rect? UnionPointChildBounds(Rect? parent, Visual child)
    {
        if (parent is not { } bounds || child.PrecomputedPointBounds is not { } childBounds ||
            !HasSupportedVisualTransform(child.LocalTransform, isRoot: false) ||
            !TryGetRectangleClipBounds(child.VisualClip, isRoot: false, out var clip))
        {
            return null;
        }

        UnionChildBounds(ref bounds, childBounds, child, clip);
        return bounds;
    }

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

            UnionChildBounds(ref parent.Bounds, bounds, visual, clipBounds);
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
        if (isRoot || clip is not RectangleGeometry rectangle ||
            rectangle.Transform is not (null or MatrixTransform { Matrix.IsIdentity: true }))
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
    private static void UnionChildBounds(ref Rect parent, Rect child, Visual visual, Rect? clipBounds)
    {
        if (clipBounds is { } clip)
        {
            child.Intersect(clip);
        }

        if (visual.LocalTransform is { Value: { IsIdentity: false } matrix })
        {
            child = matrix.TransformVisualBounds(child);
        }

        if (!child.IsEmpty)
        {
            child.Offset(visual.VisualOffset);
        }

        // WPF normalizes the child's outer bounds here and retains the parent's raw inner union.
        parent.Union(NormalizeIndeterminateHitTestBounds(child));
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

    /// <summary>Normalizes NaN bounds so they contain finite points but reject geometry intersections.</summary>
    /// <param name="bounds">The candidate bounds.</param>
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
            !TryGetRectangleClipBounds(visual.VisualClip, isRoot, out clipBounds) ||
            GetRectangleDrawingBounds(commands) is not { } drawingBounds)
        {
            return false;
        }

        bounds = drawingBounds;
        children = ((ContainerVisual)visual).Children;
        return true;
    }

    /// <summary>Unions known local rectangle commands in drawing order.</summary>
    /// <param name="commands">The built-in command storage, if available.</param>
    /// <returns>The rectangle, or null when any command is unsupported.</returns>
    private static Rect? GetRectangleDrawingBounds(DrawCommand[]? commands)
    {
        if (commands is null)
        {
            return null;
        }

        var bounds = Rect.Empty;
        foreach (var command in commands)
        {
            if (command is not RectangleDrawCommand { Brush: not null, Pen: null, RadiusX: 0, RadiusY: 0 } rectangle ||
                rectangle.Rect.Width <= 0 || rectangle.Rect.Height <= 0 || !HasFiniteBounds(rectangle.Rect))
            {
                return null;
            }

            bounds.Union(rectangle.Rect);
        }

        return NormalizeIndeterminateHitTestBounds(bounds);
    }

    /// <summary>Recognizes transforms whose values the bounds walk can read without invoking user code.</summary>
    /// <param name="transform">The visual transform, if present.</param>
    /// <param name="isRoot">Whether the visual is the hit-test root.</param>
    /// <returns>Whether the transform is supported at this position in the tree.</returns>
    private static bool HasSupportedVisualTransform(Transform? transform, bool isRoot) =>
        transform is null || (!isRoot && transform is MatrixTransform { IsFrozen: true } or ScaleTransform);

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
    /// <param name="usePointBounds">Whether cached rectangles apply to this subtree.</param>
    /// <returns>Whether traversal should continue.</returns>
    private static bool HitTestChildren(Visual visual, Point point, HitTestFilterCallback? filter, HitTestResultCallback callback, bool usePointBounds)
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

            if (!HitTestPoint(child, childPoint, filter, callback, usePointBounds))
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
    /// <param name="usePointBounds">Whether cached rectangles apply to this subtree.</param>
    /// <returns>Whether traversal should continue.</returns>
    private static bool HitTestPoint(Visual visual, Point point, HitTestFilterCallback? filter, HitTestResultCallback callback, bool usePointBounds)
    {
        visual.VerifyAccess();
        var bounds = usePointBounds ? GetRetainedPointBounds(visual) : null;
        if (bounds is { } knownBounds && !knownBounds.Contains(point))
        {
            return true;
        }

        if (IsPointClipped(visual, point))
        {
            return true;
        }

        usePointBounds &= bounds.HasValue;
        var behavior = filter?.Invoke(visual) ?? HitTestFilterBehavior.Continue;
        return behavior switch
        {
            HitTestFilterBehavior.Stop => false,
            HitTestFilterBehavior.ContinueSkipSelfAndChildren => true,
            HitTestFilterBehavior.ContinueSkipSelf => HitTestChildren(visual, point, filter, callback, usePointBounds),
            HitTestFilterBehavior.ContinueSkipChildren => HitTestSelf(visual, point, filter, callback),
            _ => HitTestChildren(visual, point, filter, callback, usePointBounds) && HitTestSelf(visual, point, filter, callback),
        };
    }

    /// <summary>Reads the last computed rectangle, including the initial empty snapshot for a new built-in visual.</summary>
    /// <param name="visual">The visual being visited.</param>
    /// <returns>The retained rectangle, or null when its bounds are unknown.</returns>
    private static Rect? GetRetainedPointBounds(Visual visual) =>
        !visual.HasPrecomputedPointBounds && GetKnownVisualCommands(visual) is not null
            ? Rect.Empty
            : visual.PrecomputedPointBounds;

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
            DrawingVisual drawing when drawing.GetType() == typeof(DrawingVisual) =>
                drawing.HitTestPoint(point) is not { } pointHit || callback(pointHit) != HitTestResultBehavior.Stop,
            UIElement { HitsOwnBounds: false } => true,
            UIElement => !new Rect(0, 0, visual.Bounds.Width, visual.Bounds.Height).Contains(point) || callback(new PointHitTestResult(visual, point)) != HitTestResultBehavior.Stop,
            _ => visual.HitTestContent(new PointHitTestParameters(point)) is not { } hit || callback(hit) != HitTestResultBehavior.Stop,
        };
    }

    /// <summary>Precomputes retained bounds and traverses a geometry query.</summary>
    /// <param name="reference">The visual in whose local coordinates the query starts.</param>
    /// <param name="geometry">The geometry query in root coordinates.</param>
    /// <param name="filterCallback">The optional traversal filter.</param>
    /// <param name="resultCallback">The result consumer.</param>
    private static void HitTestGeometryRoot(Visual reference, GeometryHitTestParameters geometry, HitTestFilterCallback? filterCallback, HitTestResultCallback resultCallback)
    {
        var isEmpty = TryPrecomputeEmptyHitTestSubtree(reference, out var useDrawingBounds);
        var rectangleQueryBounds = geometry.RectangleQueryBounds;
        var retainedBounds = GetGeometryRetainedBounds(reference, rectangleQueryBounds);
        if (isEmpty || IsRectangleGeometryRootMiss(reference, rectangleQueryBounds, retainedBounds))
        {
            return;
        }

        var query = geometry.HitGeometry;
        if (!rectangleQueryBounds.HasValue && TryGetRectangleHitTestBounds(reference, out var bounds) && AreDisjoint(bounds, query.Bounds))
        {
            return;
        }

        RectangleGeometryBounds? boundsQuery = retainedBounds.HasValue && query is PathGeometry path && rectangleQueryBounds is { } originalBounds
            ? new(path, originalBounds, Matrix.Identity, originalBounds)
            : null;
        var filter = boundsQuery.HasValue ? filterCallback : FilterPrecomputedDrawingSubtrees(reference, filterCallback, useDrawingBounds);
        var wasRectangleBoundsTraversalActive = _isRectangleBoundsTraversalActive;
        _isRectangleBoundsTraversalActive |= boundsQuery.HasValue;
        try
        {
            _ = HitTestGeometry(reference, query, filter, resultCallback, boundsQuery);
        }
        finally
        {
            _isRectangleBoundsTraversalActive = wasRectangleBoundsTraversalActive;
        }
    }

    /// <summary>Refreshes the shared snapshot for an eligible query or a suspended rectangle traversal.</summary>
    /// <param name="root">The visual in whose local coordinates the query begins.</param>
    /// <param name="queryBounds">The constructor-time bounds of an unrounded rectangle, if available.</param>
    /// <returns>The root's retained bounds when the current query can use them.</returns>
    private static Rect? GetGeometryRetainedBounds(Visual root, Rect? queryBounds)
    {
        var canUseRetainedBounds = queryBounds is { Width: > 0, Height: > 0 } candidate && HasExactPathBounds(candidate) &&
            root.VisualClip is null && root.LocalTransform is null;
        var bounds = canUseRetainedBounds || _isRectangleBoundsTraversalActive ? PrecomputeRectanglePointBounds(root) : null;
        return canUseRetainedBounds && bounds is { } retained && HasFiniteBounds(retained) ? bounds : null;
    }

    /// <summary>Checks a rectangle root before requesting the lazy public geometry snapshot.</summary>
    /// <param name="root">The visual in whose local coordinates the query begins.</param>
    /// <param name="queryBounds">The constructor-time query bounds, if available.</param>
    /// <param name="retainedBounds">The root's finite cached bounds, if supported.</param>
    /// <returns>Whether the query is disjoint from known root bounds.</returns>
    private static bool IsRectangleGeometryRootMiss(Visual root, Rect? queryBounds, Rect? retainedBounds) =>
        queryBounds is { } query && (retainedBounds is { } retained
            ? !retained.IntersectsWith(query)
            : TryGetRectangleHitTestBounds(root, out var bounds) && !bounds.IntersectsWith(query));

    /// <summary>Checks whether WPF's native single-precision path bounds preserve all four query edges.</summary>
    /// <param name="bounds">The constructor-time query bounds.</param>
    /// <returns>Whether these finite edges can be used for retained descendant rejection.</returns>
    private static bool HasExactPathBounds(Rect bounds) =>
        HasFiniteBounds(bounds) && IsExactlyRepresentableAsSingle(bounds.Left) && IsExactlyRepresentableAsSingle(bounds.Top) &&
        IsExactlyRepresentableAsSingle(bounds.Right) && IsExactlyRepresentableAsSingle(bounds.Bottom);

    /// <summary>Checks whether the value keeps its representation after conversion to single precision.</summary>
    /// <param name="value">The finite path edge.</param>
    /// <returns>Whether the round trip through single precision preserves the edge.</returns>
    private static bool IsExactlyRepresentableAsSingle(double value) =>
        BitConverter.DoubleToInt64Bits(value) == BitConverter.DoubleToInt64Bits((float)value);

    /// <summary>Traverses a geometry query in each visual's local coordinate system.</summary>
    /// <param name="visual">The current visual.</param>
    /// <param name="geometry">The local query region.</param>
    /// <param name="filter">The optional subtree filter.</param>
    /// <param name="callback">The result consumer.</param>
    /// <param name="boundsQuery">The original rectangle bounds and their cumulative placement, when supported.</param>
    /// <returns>Whether traversal should continue.</returns>
    private static bool HitTestGeometry(Visual visual, Geometry geometry, HitTestFilterCallback? filter, HitTestResultCallback callback, RectangleGeometryBounds? boundsQuery)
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

        if (IsOutsideGeometryBounds(visual, geometry, ref boundsQuery))
        {
            return true;
        }

        var behavior = filter?.Invoke(visual) ?? HitTestFilterBehavior.Continue;
        return behavior switch
        {
            HitTestFilterBehavior.Stop => false,
            HitTestFilterBehavior.ContinueSkipSelfAndChildren => true,
            HitTestFilterBehavior.ContinueSkipSelf => HitTestGeometryChildren(visual, geometry, filter, callback, boundsQuery),
            HitTestFilterBehavior.ContinueSkipChildren => HitTestGeometrySelf(visual, geometry, callback),
            _ => HitTestGeometryChildren(visual, geometry, filter, callback, boundsQuery) && HitTestGeometrySelf(visual, geometry, callback),
        };
    }

    /// <summary>Tests the query against the applicable visual bounds in local coordinates.</summary>
    /// <param name="visual">The visual supplying its retained inner bounds.</param>
    /// <param name="geometry">The local query region used for a viewport.</param>
    /// <param name="boundsQuery">The rectangle query, cleared for unsupported subtrees.</param>
    /// <returns>Whether the retained bounds exclude the query.</returns>
    private static bool IsOutsideGeometryBounds(Visual visual, Geometry geometry, ref RectangleGeometryBounds? boundsQuery)
    {
        if (visual is Viewport3DVisual viewport)
        {
            boundsQuery = null;
            return !viewport.GetGeometryHitTestBounds().IntersectsWith(geometry.Bounds);
        }

        if (boundsQuery is not { } rectangle)
        {
            return false;
        }

        // Root admission stays finite; callbacks can make supported retained bounds nonfinite.
        if (GetRetainedPointBounds(visual) is { } known)
        {
            return !known.IntersectsWith(rectangle.LocalBounds);
        }

        boundsQuery = null;
        return false;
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
    private static bool HitTestGeometrySelf(Visual visual, Geometry geometry, HitTestResultCallback callback)
    {
        var hit = visual is DrawingVisual drawing && drawing.GetType() == typeof(DrawingVisual) && drawing.TryHitRectangle(geometry, out var detail)
            ? drawing.GetGeometryReport(detail)
            : visual.HitTestContent(new GeometryHitTestParameters(geometry));
        return hit is null || callback(hit) != HitTestResultBehavior.Stop;
    }

    /// <summary>Maps a query geometry into children in foremost-first order.</summary>
    /// <param name="visual">The parent visual.</param>
    /// <param name="geometry">The parent-local query.</param>
    /// <param name="filter">The optional subtree filter.</param>
    /// <param name="callback">The result consumer.</param>
    /// <param name="boundsQuery">The original rectangle bounds and their cumulative placement, when supported.</param>
    /// <returns>Whether traversal should continue.</returns>
    private static bool HitTestGeometryChildren(Visual visual, Geometry geometry, HitTestFilterCallback? filter, HitTestResultCallback callback, RectangleGeometryBounds? boundsQuery)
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

            var childBoundsQuery = boundsQuery?.Map(matrix);
            var local = CreateChildQueryGeometry(geometry, matrix, childBoundsQuery);
            if (!HitTestGeometry(child, local, filter, callback, childBoundsQuery))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Applies a single transform to the original rectangle points before computing path bounds.</summary>
    /// <param name="parent">The parent-local geometry used when the rectangle path is unavailable.</param>
    /// <param name="placement">The inverse placement from parent to child.</param>
    /// <param name="rectangle">The original rectangle path and its cumulative inverse placement, when supported.</param>
    /// <returns>The child-local geometry for clipping and hit testing.</returns>
    private static GeometryGroup CreateChildQueryGeometry(Geometry parent, Matrix placement, RectangleGeometryBounds? rectangle) => new()
    {
        Transform = new MatrixTransform(rectangle?.Transform ?? placement),
        Children = new() { rectangle?.Path ?? parent },
    };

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

    /// <summary>Carries the original rectangle path and bounds through cumulative query placement.</summary>
    /// <param name="Path">The frozen, untransformed query path.</param>
    /// <param name="Original">The rectangle in root coordinates.</param>
    /// <param name="Transform">The cumulative inverse placement into the current visual.</param>
    /// <param name="LocalBounds">The raw transformed rectangle in local coordinates.</param>
    private readonly record struct RectangleGeometryBounds(PathGeometry Path, Rect Original, Matrix Transform, Rect LocalBounds)
    {
        /// <summary>Appends a child placement to the original path and bounds.</summary>
        /// <param name="placement">The inverse placement into the child.</param>
        /// <returns>The local rectangle query, including nonfinite placement results.</returns>
        internal RectangleGeometryBounds Map(Matrix placement)
        {
            var transform = Transform * placement;
            var bounds = transform.TransformVisualBounds(Original);
            return new(Path, Original, transform, bounds);
        }
    }
}
