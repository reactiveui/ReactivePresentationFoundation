// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Captures each actual raw-visual bridge independently of ordinary context inheritance.</summary>
public partial class Visual
{
    /// <summary>Captures every physical edge up to the root before application callbacks.</summary>
    /// <returns>A callback-free predicate over the captured physical ownership.</returns>
    internal Func<bool> CaptureEnabledVisualOwnership()
    {
        List<(Visual Child, Visual? Parent, ulong Version)> edges = [];
        for (Visual? child = this; child is not null; child = child.ParentVisual)
        {
            edges.Add((child, child.ParentVisual, child._parentChangeVersion));
        }

        return () => AreEnabledEdgesCurrent(edges);
    }

    /// <summary>Captures nearest UI elements across retained visual bridges without virtual enumeration.</summary>
    /// <param name="children">Receives captured child routes.</param>
    /// <param name="sourceCurrent">Checks whether the source transition remains current.</param>
    internal void CaptureEnabledVisualChildren(List<EnabledConstraintRoute> children, Func<bool> sourceCurrent)
    {
        if (!sourceCurrent())
        {
            return;
        }

        List<(Visual Child, Visual? Parent, ulong Version)> edges = [];
        CaptureEnabledVisualChildrenCore(this, children, edges);
    }

    /// <summary>Copies the complete edge prefix for each captured child before admission begins.</summary>
    /// <param name="parent">The captured visual parent.</param>
    /// <param name="children">Receives captured child routes.</param>
    /// <param name="edges">The retained physical edge snapshots.</param>
    private static void CaptureEnabledVisualChildrenCore(
        Visual parent,
        List<EnabledConstraintRoute> children,
        List<(Visual Child, Visual? Parent, ulong Version)> edges)
    {
        foreach (var child in parent._children)
        {
            edges.Add((child, parent, child._parentChangeVersion));
            if (child is UIElement element)
            {
                var route = edges.ToArray();

                // The route only answers for its own edges. Whoever follows it also asks the source, and asking it here as well would
                // double the cost of the check at every level of the tree.
                children.Add(new(element, () => AreEnabledEdgesCurrent(route)));
            }
            else
            {
                CaptureEnabledVisualChildrenCore(child, children, edges);
            }

            edges.RemoveAt(edges.Count - 1);
        }
    }

    /// <summary>Checks exact pointers, retained membership and monotonic revisions without callbacks.</summary>
    /// <param name="edges">The retained physical edge snapshots.</param>
    /// <returns>Whether every captured physical edge remains current.</returns>
    private static bool AreEnabledEdgesCurrent(IReadOnlyList<(Visual Child, Visual? Parent, ulong Version)> edges)
    {
        foreach (var edge in edges)
        {
            if (edge.Child._parentChangeVersion != edge.Version || !ReferenceEquals(edge.Child.ParentVisual, edge.Parent) ||
                (edge.Parent is { } parent && parent.IndexOfChildIdentity(edge.Child) < 0))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Retains physical edges on the stack while the nearest input parent's virtual value is read.</summary>
    /// <param name="node">The physical ancestor being captured.</param>
    /// <param name="candidate">The nearest input ancestor, if already found.</param>
    /// <param name="required">Whether native synchronization requires actual coercion.</param>
    /// <returns>Whether every captured edge remains current after the application callback.</returns>
    private static bool TryReadEnabledParentGate(Visual node, UIElement? candidate, out bool required)
    {
        var parent = node.ParentVisual;
        var version = node._parentChangeVersion;
        candidate ??= node as UIElement;
        if (parent is null)
        {
            required = candidate?.GetValue(UIElement.IsEnabledProperty) is false;
        }
        else if (!TryReadEnabledParentGate(parent, candidate, out required))
        {
            return false;
        }

        return node._parentChangeVersion == version && ReferenceEquals(node.ParentVisual, parent) &&
            (parent is null || parent.IndexOfChildIdentity(node) >= 0);
    }

    /// <summary>Synchronizes only a disabled old or new visual input parent, as native topology publication does.</summary>
    /// <param name="parent">The captured visual parent.</param>
    /// <param name="oldParent">The retained owner used when the child was removed.</param>
    /// <param name="version">The committed parent revision.</param>
    private void RefreshEnabledVisualParent(Visual? parent, Visual oldParent, ulong version)
    {
        if (_parentChangeVersion != version || !ReferenceEquals(ParentVisual, parent))
        {
            return;
        }

        if (!TryReadEnabledParentGate(parent ?? oldParent, null, out var required) || !required ||
            _parentChangeVersion != version || !ReferenceEquals(ParentVisual, parent))
        {
            return;
        }

        RefreshDisabledEnabledVisualParent(parent, version);
    }

    /// <summary>Captures the full admitted route only after native synchronization requires coercion.</summary>
    /// <param name="parent">The captured visual parent.</param>
    /// <param name="version">The committed parent revision.</param>
    private void RefreshDisabledEnabledVisualParent(Visual? parent, ulong version)
    {
        var ownership = CaptureEnabledVisualOwnership();
        bool Current() => _parentChangeVersion == version && ReferenceEquals(ParentVisual, parent) && ownership();
        if (!Current())
        {
            return;
        }

        EnabledConstraint.RefreshVisual(this, Current);
    }
}
