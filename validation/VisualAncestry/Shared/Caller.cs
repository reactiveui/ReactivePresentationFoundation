// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace VisualDeclaredFixture;

/// <summary>Checks an actual custom visual graph and the missing ancestry contracts.</summary>
public static class Caller
{
    /// <summary>Identifies the two root children in the example graph.</summary>
    private const int RootChildCount = 2;

    /// <summary>Confirms the existing canonical child and parent APIs on an actual graph.</summary>
    /// <returns>Whether the real declared children and physical parents agree.</returns>
    public static bool Control()
    {
        var graph = CreateGraph();
        var before = ReferenceEquals(VisualTreeHelper.GetParent(graph.Leaf), graph.Left) &&
            ReferenceEquals(VisualTreeHelper.GetParent(graph.Left), graph.Root) &&
            VisualTreeHelper.GetChildrenCount(graph.Root) == RootChildCount &&
            ReferenceEquals(VisualTreeHelper.GetChild(graph.Root, 0), graph.Left);
        graph.Left.Remove(graph.Leaf);
        return before && VisualTreeHelper.GetParent(graph.Leaf) is null && VisualTreeHelper.GetChildrenCount(graph.Left) == 0;
    }

    /// <summary>Invokes the three canonical missing members on actual related visuals.</summary>
    /// <returns>Whether the declared ancestor and common-ancestor results are correct.</returns>
    public static bool Queries()
    {
        var graph = CreateGraph();
        return graph.Root.IsAncestorOf(descendant: graph.Leaf) &&
            graph.Leaf.IsDescendantOf(ancestor: graph.Root) &&
            ReferenceEquals(graph.Left.FindCommonVisualAncestor(otherVisual: graph.Right), graph.Root);
    }

    /// <summary>Checks the existing physical parent bridge from 3D nodes into a 2D visual.</summary>
    /// <returns>Whether the actual bridge has the expected parent identities.</returns>
    public static bool MixedControl()
    {
        TreeVisual root = new();
        Viewport3DVisual viewport = new();
        ModelVisual3D model = new();
        ModelVisual3D leaf = new();
        root.Append(viewport);
        viewport.Children.Add(model);
        model.Children.Add(leaf);
        return ReferenceEquals(VisualTreeHelper.GetParent(viewport), root) &&
            ReferenceEquals(VisualTreeHelper.GetParent(model), viewport) &&
            ReferenceEquals(VisualTreeHelper.GetParent(leaf), model);
    }

    /// <summary>Creates the same small physical graph for both independent actors.</summary>
    /// <returns>The root, two siblings and a grandchild.</returns>
    private static (TreeVisual Root, TreeVisual Left, TreeVisual Right, TreeVisual Leaf) CreateGraph()
    {
        TreeVisual root = new();
        TreeVisual left = new();
        TreeVisual right = new();
        TreeVisual leaf = new();
        root.Append(left);
        root.Append(right);
        left.Append(leaf);
        return (root, left, right, leaf);
    }
}
