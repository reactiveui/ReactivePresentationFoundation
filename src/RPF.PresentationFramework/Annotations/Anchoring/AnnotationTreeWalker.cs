// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/PrePostDescendentsWalker.cs.
using System.Windows.Media;

namespace MS.Internal.Annotations.Anchoring;

/// <summary>Walks the visual tree below a node, calling a callback before the children of each node and one after them.</summary>
internal static class AnnotationTreeWalker
{
    /// <summary>Walks the tree.</summary>
    /// <remarks>A callback gets the visited node, the data of the walk and whether the node was reached through the visual tree.</remarks>
    /// <typeparam name="T">The type of the data that the walk carries.</typeparam>
    /// <param name="root">The node to start at.</param>
    /// <param name="skipStartNode">Whether the callbacks skip the start node, and only its descendants are visited.</param>
    /// <param name="preVisit">The callback before the children; false skips the children.</param>
    /// <param name="postVisit">The callback after the children, which is also called for a node whose children were skipped.</param>
    /// <param name="data">The data that is passed to the callbacks.</param>
    internal static void Walk<T>(DependencyObject root, bool skipStartNode, Func<DependencyObject, T, bool, bool> preVisit, Func<DependencyObject, T, bool, bool>? postVisit, T data)
    {
        ArgumentNullException.ThrowIfNull(root);
        if (skipStartNode)
        {
            WalkChildren(root, preVisit, postVisit, data);
            return;
        }

        WalkNode(root, preVisit, postVisit, data);
    }

    /// <summary>Visits a node and its descendants.</summary>
    /// <typeparam name="T">The type of the data that the walk carries.</typeparam>
    /// <param name="node">The node.</param>
    /// <param name="preVisit">The callback before the children.</param>
    /// <param name="postVisit">The callback after the children.</param>
    /// <param name="data">The data.</param>
    private static void WalkNode<T>(DependencyObject node, Func<DependencyObject, T, bool, bool> preVisit, Func<DependencyObject, T, bool, bool>? postVisit, T data)
    {
        if (preVisit(node, data, true))
        {
            WalkChildren(node, preVisit, postVisit, data);
        }

        _ = postVisit?.Invoke(node, data, true);
    }

    /// <summary>Visits the visual children of a node.</summary>
    /// <typeparam name="T">The type of the data that the walk carries.</typeparam>
    /// <param name="node">The node.</param>
    /// <param name="preVisit">The callback before the children.</param>
    /// <param name="postVisit">The callback after the children.</param>
    /// <param name="data">The data.</param>
    private static void WalkChildren<T>(DependencyObject node, Func<DependencyObject, T, bool, bool> preVisit, Func<DependencyObject, T, bool, bool>? postVisit, T data)
    {
        if (node is not Visual visual)
        {
            return;
        }

        var count = VisualTreeHelper.GetChildrenCount(visual);
        for (var i = 0; i < count; i++)
        {
            WalkNode(VisualTreeHelper.GetChild(visual, i), preVisit, postVisit, data);
        }
    }
}
