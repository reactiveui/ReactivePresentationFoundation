// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using RPF.Accessibility.Mirror;

namespace RPF.Linux.AtSpi;

/// <summary>
/// Works with node positions in the three coordinate spaces a screen reader may ask for. Nodes store their position relative to the parent, so
/// a window that moves needs no update of what is inside it. Every method needs the store lock to be held by the caller.
/// </summary>
internal static class AtSpiGeometry
{
    /// <summary>The coordinate type for the whole screen.</summary>
    internal const uint ScreenCoordinates = 0;

    /// <summary>The coordinate type for the node's top level window.</summary>
    internal const uint WindowCoordinates = 1;

    /// <summary>The coordinate type for the node's parent.</summary>
    internal const uint ParentCoordinates = 2;

    /// <summary>Gets the screen position of a node's top left corner.</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="slot">The node.</param>
    /// <returns>The position, which is the sum of the offsets from the root.</returns>
    internal static (int X, int Y) Absolute(NodeStore store, int slot)
    {
        var x = 0;
        var y = 0;
        for (var current = slot; current >= 0; current = store.At(current).Parent)
        {
            ref var node = ref store.At(current);
            x += node.X;
            y += node.Y;
        }

        return (x, y);
    }

    /// <summary>Gets the top left corner of the space coordinates are measured from.</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="slot">The node.</param>
    /// <param name="coordinateType">The coordinate type.</param>
    /// <returns>The corner in screen coordinates.</returns>
    internal static (int X, int Y) OriginOf(NodeStore store, int slot, uint coordinateType)
    {
        if (coordinateType == ParentCoordinates)
        {
            var parent = store.At(slot).Parent;
            return parent < 0 ? (0, 0) : Absolute(store, parent);
        }

        if (coordinateType != WindowCoordinates)
        {
            return (0, 0);
        }

        var window = WindowOf(store, slot);
        return window < 0 ? (0, 0) : Absolute(store, window);
    }

    /// <summary>Gets the position and size of a node in a coordinate space.</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="slot">The node.</param>
    /// <param name="coordinateType">The coordinate type.</param>
    /// <returns>The position and size.</returns>
    internal static (int X, int Y, int Width, int Height) Extents(NodeStore store, int slot, uint coordinateType)
    {
        var (x, y) = Absolute(store, slot);
        var (originX, originY) = OriginOf(store, slot, coordinateType);
        ref var node = ref store.At(slot);
        return (x - originX, y - originY, node.Width, node.Height);
    }

    /// <summary>Finds the deepest node under a point, looking at the later children first because they are drawn on top.</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="slot">The node to search in.</param>
    /// <param name="originX">The screen position of the node's left edge.</param>
    /// <param name="originY">The screen position of the node's top edge.</param>
    /// <param name="pointX">How far the point is from the left of the screen.</param>
    /// <param name="pointY">How far the point is from the top of the screen.</param>
    /// <returns>The slot, or -1 when the point is outside.</returns>
    internal static int HitTest(NodeStore store, int slot, int originX, int originY, int pointX, int pointY)
    {
        ref var node = ref store.At(slot);
        var isRoot = slot == NodeStore.RootSlot;
        var inside = pointX >= originX && pointY >= originY && pointX < originX + node.Width && pointY < originY + node.Height;
        if (!isRoot && !inside)
        {
            return -1;
        }

        var children = node.Children;
        for (var index = children.Length - 1; index >= 0; index--)
        {
            ref var child = ref store.At(children[index]);
            var hit = HitTest(store, children[index], originX + child.X, originY + child.Y, pointX, pointY);
            if (hit >= 0)
            {
                return hit;
            }
        }

        return isRoot ? -1 : slot;
    }

    /// <summary>Finds the top level window a node is in.</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="slot">The node.</param>
    /// <returns>The window's slot, or -1.</returns>
    internal static int WindowOf(NodeStore store, int slot)
    {
        for (var current = slot; current >= 0; current = store.At(current).Parent)
        {
            if (store.At(current).ControlType == AutomationControlType.Window)
            {
                return current;
            }
        }

        return -1;
    }
}
