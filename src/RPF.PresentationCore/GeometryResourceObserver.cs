// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Observes stream content in a retained geometry or drawing graph.</summary>
internal sealed class GeometryResourceObserver : IDisposable
{
    /// <summary>The weak resource owner.</summary>
    private readonly WeakReference<object> _owner;

    /// <summary>The owner callback, which must not capture the owner.</summary>
    private readonly Action<object> _invalidate;

    /// <summary>The retained root while observation is active.</summary>
    private Freezable? _root;

    /// <summary>The mutable root whose propagated changes can replace stream descendants.</summary>
    private HashSet<Freezable> _graphNodes = [with(comparer: ReferenceEqualityComparer.Instance)];

    /// <summary>Stream descendants, including frozen streams with an open writer.</summary>
    private HashSet<StreamGeometry> _streams = [with(comparer: ReferenceEqualityComparer.Instance)];

    /// <summary>Initializes a new instance of the <see cref="GeometryResourceObserver"/> class.</summary>
    /// <param name="root">The retained geometry or drawing.</param>
    /// <param name="owner">The owner to invalidate weakly.</param>
    /// <param name="invalidate">A static owner callback.</param>
    internal GeometryResourceObserver(Freezable root, object owner, Action<object> invalidate)
    {
        _root = root;
        _owner = new(owner);
        _invalidate = invalidate;
        Refresh();
    }

    /// <summary>Detaches all resource handlers.</summary>
    public void Dispose()
    {
        foreach (var node in _graphNodes)
        {
            if (!node.IsFrozen)
            {
                node.Changed -= OnGraphChanged;
            }
        }

        foreach (var stream in _streams)
        {
            stream.ContentChanged -= OnContentChanged;
        }

        _graphNodes.Clear();
        _streams.Clear();
        _root = null;
    }

    /// <summary>Checks whether a root can publish or acquire stream content.</summary>
    /// <param name="root">The retained root.</param>
    /// <returns>Whether stream observation is useful.</returns>
    internal static bool CanObserve(Freezable root) => root is StreamGeometry || CanContainStreams(root);

    /// <summary>Collects all stream descendants, guarding shared or cyclic graphs.</summary>
    /// <param name="resource">The current resource.</param>
    /// <param name="visited">Resources already traversed.</param>
    /// <param name="streams">Stream descendants.</param>
    private static void Collect(
        Freezable resource,
        HashSet<Freezable> visited,
        HashSet<StreamGeometry> streams)
    {
        if (!visited.Add(resource))
        {
            return;
        }

        if (resource is StreamGeometry stream)
        {
            _ = streams.Add(stream);
            return;
        }

        CollectDescendants(resource, visited, streams);
    }

    /// <summary>Traverses child resources exposed by a compound geometry or drawing.</summary>
    /// <param name="resource">The current compound resource.</param>
    /// <param name="visited">Resources already traversed.</param>
    /// <param name="streams">Stream descendants.</param>
    private static void CollectDescendants(Freezable resource, HashSet<Freezable> visited, HashSet<StreamGeometry> streams)
    {
        if (CollectGeometry(resource, visited, streams))
        {
            return;
        }

        CollectPaint(resource, visited, streams);
    }

    /// <summary>Identifies roots whose child references can introduce a stream later.</summary>
    /// <param name="resource">The root resource.</param>
    /// <returns>Whether graph changes require stream reconciliation.</returns>
    private static bool CanContainStreams(Freezable resource) =>
        CanContainGeometry(resource) || CanContainPaint(resource);

    /// <summary>Identifies geometry and drawing graph containers.</summary>
    /// <param name="resource">The possible container.</param>
    /// <returns>Whether it can contain geometry descendants.</returns>
    private static bool CanContainGeometry(Freezable resource) =>
        resource is GeometryGroup or GeometryCollection or CombinedGeometry or DrawingGroup or DrawingCollection or GeometryDrawing;

    /// <summary>Identifies paint and image graph containers.</summary>
    /// <param name="resource">The possible container.</param>
    /// <returns>Whether it can contain drawing descendants.</returns>
    private static bool CanContainPaint(Freezable resource) =>
        resource is Pen or DrawingBrush or DrawingImage or ImageDrawing or ImageBrush;

    /// <summary>Traverses geometry and drawing containers.</summary>
    /// <param name="resource">The resource being visited.</param>
    /// <param name="visited">Previously visited identities.</param>
    /// <param name="streams">The collected stream resources.</param>
    /// <returns>Whether a geometry container was handled.</returns>
    private static bool CollectGeometry(Freezable resource, HashSet<Freezable> visited, HashSet<StreamGeometry> streams)
    {
        if (resource is GeometryGroup group)
        {
            CollectOptional(group.Children, visited, streams);
            return true;
        }

        if (resource is GeometryCollection collection)
        {
            CollectItems(collection, visited, streams);
            return true;
        }

        if (resource is CombinedGeometry combined)
        {
            CollectOptional(combined.Geometry1, visited, streams);
            CollectOptional(combined.Geometry2, visited, streams);
            return true;
        }

        if (resource is DrawingGroup drawingGroup)
        {
            CollectOptional(drawingGroup.ClipGeometry, visited, streams);
            CollectOptional(drawingGroup.OpacityMask, visited, streams);
            CollectOptional(drawingGroup.Children, visited, streams);
            return true;
        }

        if (resource is DrawingCollection drawings)
        {
            CollectItems(drawings, visited, streams);
            return true;
        }

        if (resource is not GeometryDrawing geometryDrawing)
        {
            return false;
        }

        CollectOptional(geometryDrawing.Geometry, visited, streams);
        CollectOptional(geometryDrawing.Brush, visited, streams);
        CollectOptional(geometryDrawing.Pen, visited, streams);
        return true;
    }

    /// <summary>Traverses paint and image containers.</summary>
    /// <param name="resource">The resource being visited.</param>
    /// <param name="visited">Previously visited identities.</param>
    /// <param name="streams">The collected stream resources.</param>
    private static void CollectPaint(Freezable resource, HashSet<Freezable> visited, HashSet<StreamGeometry> streams)
    {
        if (resource is Pen pen)
        {
            CollectOptional(pen.Brush, visited, streams);
            return;
        }

        if (resource is DrawingBrush drawingBrush)
        {
            CollectOptional(drawingBrush.Drawing, visited, streams);
            return;
        }

        if (resource is DrawingImage drawingImage)
        {
            CollectOptional(drawingImage.Drawing, visited, streams);
            return;
        }

        if (resource is ImageDrawing imageDrawing)
        {
            CollectOptional(imageDrawing.ImageSource, visited, streams);
            return;
        }

        if (resource is not ImageBrush imageBrush)
        {
            return;
        }

        CollectOptional(imageBrush.ImageSource, visited, streams);
    }

    /// <summary>Collects an optional child resource.</summary>
    /// <param name="resource">The optional child.</param>
    /// <param name="visited">Resources already traversed.</param>
    /// <param name="streams">Stream descendants.</param>
    private static void CollectOptional(
        Freezable? resource,
        HashSet<Freezable> visited,
        HashSet<StreamGeometry> streams)
    {
        if (resource is null)
        {
            return;
        }

        Collect(resource, visited, streams);
    }

    /// <summary>Visits each resource in a geometry or drawing collection.</summary>
    /// <param name="items">The child resources.</param>
    /// <param name="visited">Resources already traversed.</param>
    /// <param name="streams">Stream descendants.</param>
    private static void CollectItems(
        IEnumerable<Freezable> items,
        HashSet<Freezable> visited,
        HashSet<StreamGeometry> streams)
    {
        foreach (var item in items)
        {
            Collect(item, visited, streams);
        }
    }

    /// <summary>Reconciles subscriptions after a graph edit.</summary>
    private void Refresh()
    {
        if (_root is null)
        {
            return;
        }

        var nodes = new HashSet<Freezable>(ReferenceEqualityComparer.Instance);
        var streams = new HashSet<StreamGeometry>(ReferenceEqualityComparer.Instance);
        var visited = new HashSet<Freezable>(ReferenceEqualityComparer.Instance);
        Collect(_root, visited, streams);
        if (!_root.IsFrozen && CanContainStreams(_root))
        {
            _ = nodes.Add(_root);
        }

        foreach (var node in nodes)
        {
            if (!_graphNodes.Contains(node))
            {
                node.Changed += OnGraphChanged;
            }
        }

        foreach (var stream in streams)
        {
            if (!_streams.Contains(stream))
            {
                stream.ContentChanged += OnContentChanged;
            }
        }

        RemoveStale(nodes, streams);
        _graphNodes = nodes;
        _streams = streams;
    }

    /// <summary>Detaches handlers from resources removed from the graph.</summary>
    /// <param name="nodes">The current graph nodes.</param>
    /// <param name="streams">The current stream nodes.</param>
    private void RemoveStale(HashSet<Freezable> nodes, HashSet<StreamGeometry> streams)
    {
        foreach (var node in _graphNodes)
        {
            if (!nodes.Contains(node) && !node.IsFrozen)
            {
                node.Changed -= OnGraphChanged;
            }
        }

        foreach (var stream in _streams)
        {
            if (!streams.Contains(stream))
            {
                stream.ContentChanged -= OnContentChanged;
            }
        }
    }

    /// <summary>Rewires streams after a root or owned descendant changes.</summary>
    /// <param name="sender">The changed graph root.</param>
    /// <param name="args">The change arguments.</param>
    private void OnGraphChanged(object? sender, EventArgs args)
    {
        if (_owner.TryGetTarget(out _))
        {
            Refresh();
        }
        else
        {
            Dispose();
        }
    }

    /// <summary>Invalidates the live owner after stream content publication.</summary>
    /// <param name="sender">The changed stream.</param>
    /// <param name="args">The change arguments.</param>
    private void OnContentChanged(object? sender, EventArgs args)
    {
        if (_owner.TryGetTarget(out var owner))
        {
            _invalidate(owner);
        }
        else
        {
            Dispose();
        }
    }
}
