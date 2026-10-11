// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;

namespace RPF.Presentation;

/// <summary>Lets the host of a native window run the drags that start in the window with the service of the operating system, so they can leave the application.</summary>
public static class NativeDragDropHost
{
    /// <summary>The native drag service of each root visual.</summary>
    private static readonly ConditionalWeakTable<Visual, INativeDragSource> Sources = [];

    /// <summary>Makes a native drag service run the drags that start in a window.</summary>
    /// <param name="root">The root visual of the window.</param>
    /// <param name="source">The native drag service of the window.</param>
    public static void Register(Visual root, INativeDragSource source)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(source);
        Sources.AddOrUpdate(root, source);
    }

    /// <summary>Removes the native drag service of a window.</summary>
    /// <param name="root">The root visual of the window.</param>
    public static void Unregister(Visual root)
    {
        ArgumentNullException.ThrowIfNull(root);
        _ = Sources.Remove(root);
    }

    /// <summary>Finds the native drag service of the window that shows an element.</summary>
    /// <param name="element">The element a drag starts from.</param>
    /// <returns>The service, or null when the drag runs inside the process.</returns>
    internal static INativeDragSource? Find(DependencyObject element)
    {
        if (element is not Visual visual)
        {
            return null;
        }

        while (visual.ParentVisual is { } parent)
        {
            visual = parent;
        }

        return Sources.TryGetValue(visual, out var source) ? source : null;
    }
}
