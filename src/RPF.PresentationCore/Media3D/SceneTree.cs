// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Media3D;

/// <summary>Bridges actual three-dimensional ownership into its two-dimensional viewport.</summary>
internal static class SceneTree
{
    /// <summary>Reads an actual child without fabricating a two-dimensional wrapper.</summary>
    /// <param name="node">The owner-thread visual.</param>
    /// <param name="index">The child index.</param>
    /// <returns>The owned visual node.</returns>
    internal static DependencyObject Child(DependencyObject node, int index) => node switch
    {
        Viewport2DVisual3D host => host.Visual is { } hosted && index == 0 ? hosted : throw new ArgumentOutOfRangeException(nameof(index)),
        Visual3D visual => visual.ChildAt(index),
        Viewport3DVisual viewport => viewport.Children[index],
        Visual visual => visual.DeclaredVisualChild(index),
        _ => throw new ArgumentException("The object is not a visual.", nameof(node)),
    };

    /// <summary>Counts actual owned visual children across the viewport bridge.</summary>
    /// <param name="node">The owner-thread visual.</param>
    /// <returns>The number of visual children.</returns>
    internal static int Count(DependencyObject node) => node switch
    {
        Viewport2DVisual3D host => host.HostedChildrenCount,
        Visual3D visual => visual.ChildCount,
        Viewport3DVisual viewport => viewport.Children.Count,
        Visual visual => visual.DeclaredVisualChildrenCount,
        _ => 0,
    };

    /// <summary>Reads the actual parent of a supported visual node.</summary>
    /// <param name="node">The owner-thread visual.</param>
    /// <returns>The actual parent, or null for a root.</returns>
    internal static DependencyObject? Parent(DependencyObject node) => node switch
    {
        Visual3D visual => visual.Parent3D,
        Visual visual => visual.ParentVisual ?? (DependencyObject?)visual.Host3D,
        _ => null,
    };

    /// <summary>Finds the viewport owning a node's three-dimensional tree.</summary>
    /// <param name="owner">The owner-thread scene node.</param>
    /// <returns>The owning viewport, or null while detached.</returns>
    internal static Viewport3DVisual? Viewport(DependencyObject owner)
    {
        for (DependencyObject? node = owner; node is not null; node = Parent(node))
        {
            if (node is Viewport3DVisual viewport)
            {
                return viewport;
            }
        }

        return null;
    }
}
