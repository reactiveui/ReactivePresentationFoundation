// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Annotations/Anchoring/PathNode.cs.
using System.Collections;
using System.Windows.Annotations;
using System.Windows.Documents;
using System.Windows.Media;

namespace MS.Internal.Annotations.Anchoring;

/// <summary>A node of the tree of the elements between the selected content and the root of the annotation service.</summary>
internal sealed class PathNode
{
    /// <summary>Identifies the attached property that holds the parent of an element that is not in the tree of its parent.</summary>
    internal static readonly DependencyProperty HiddenParentProperty = DependencyProperty.RegisterAttached(
        "HiddenParent",
        typeof(DependencyObject),
        typeof(PathNode));

    /// <summary>The children of the node.</summary>
    private ArrayList _children = new(1);

    /// <summary>Initializes a new instance of the <see cref="PathNode"/> class.</summary>
    /// <param name="node">The element of the node.</param>
    internal PathNode(DependencyObject node)
    {
        ArgumentNullException.ThrowIfNull(node);
        Node = node;
    }

    /// <summary>Gets the element of the node.</summary>
    internal DependencyObject Node { get; }

    /// <summary>Gets the children of the node.</summary>
    internal IList Children => _children;

    /// <summary>Determines whether another object is a node of the same element.</summary>
    /// <param name="obj">The object.</param>
    /// <returns>True when the nodes have the same element.</returns>
    public override bool Equals(object? obj) => obj is PathNode other && Node.Equals(other.Node);

    /// <summary>Gets a hash code of the element.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode() => Node.GetHashCode();

    /// <summary>Builds the tree of the paths from a service root to elements.</summary>
    /// <param name="nodes">The elements.</param>
    /// <returns>The node of the service root, or null when there are no elements.</returns>
    internal static PathNode? BuildPathForElements(IEnumerable<DependencyObject> nodes)
    {
        ArgumentNullException.ThrowIfNull(nodes);
        PathNode? firstPathNode = null;
        foreach (var node in nodes)
        {
            var branch = BuildPathForElement(node);
            if (firstPathNode is null)
            {
                firstPathNode = branch;
            }
            else
            {
                AddBranchToPath(firstPathNode, branch);
            }
        }

        firstPathNode?.FreezeChildren();
        return firstPathNode;
    }

    /// <summary>Gets the parent element of an element, skipping parents that are not elements.</summary>
    /// <param name="node">The element.</param>
    /// <returns>The parent, or null.</returns>
    internal static DependencyObject? GetParent(DependencyObject node)
    {
        var current = node;
        while (true)
        {
            var parent = current.GetValue(HiddenParentProperty) as DependencyObject;
            if (parent is null && current is Visual visual)
            {
                parent = VisualTreeHelper.GetParent(visual);
            }

            parent ??= LogicalTreeHelper.GetParent(current);
            parent ??= (current as FlowDocument)?.FormattingOwner;
            if (parent is null or FrameworkElement or FrameworkContentElement)
            {
                return parent;
            }

            current = parent;
        }
    }

    /// <summary>Builds the path from an element up to the service root.</summary>
    /// <param name="node">The element.</param>
    /// <returns>The node of the topmost element.</returns>
    private static PathNode BuildPathForElement(DependencyObject node)
    {
        PathNode? childNode = null;
        DependencyObject? current = node;
        while (current is not null)
        {
            PathNode pathNode = new(current);
            if (childNode is not null)
            {
                _ = pathNode._children.Add(childNode);
            }

            childNode = pathNode;
            if (current.ReadLocalValue(AnnotationService.ServiceProperty) != DependencyProperty.UnsetValue)
            {
                break;
            }

            current = GetParent(current);
        }

        return childNode!;
    }

    /// <summary>Merges a path into a tree of paths that starts at the same element.</summary>
    /// <param name="path">The tree.</param>
    /// <param name="branch">The path.</param>
    private static void AddBranchToPath(PathNode path, PathNode branch)
    {
        var fp = path;
        var sp = branch;
        while (fp.Node.Equals(sp.Node) && sp._children.Count > 0)
        {
            var branchNode = (PathNode)sp._children[0]!;
            var found = false;
            foreach (PathNode fpn in fp._children)
            {
                if (fpn.Equals(branchNode))
                {
                    found = true;
                    sp = branchNode;
                    fp = fpn;
                    break;
                }
            }

            if (found)
            {
                continue;
            }

            _ = fp._children.Add(branchNode);
            return;
        }
    }

    /// <summary>Makes the children of the node and its descendants read-only.</summary>
    private void FreezeChildren()
    {
        foreach (PathNode node in _children)
        {
            node.FreezeChildren();
        }

        _children = ArrayList.ReadOnly(_children);
    }
}
