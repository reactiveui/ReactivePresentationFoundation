// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using RPF.Accessibility.Mirror;

namespace RPF.Platform.MacOS;

/// <summary>
/// Converts the positions of the node table, which are relative to the parent with y growing downward, to the screen coordinates of Cocoa, where the
/// origin is the bottom left corner of the screen and y grows upward. The content view of the window is the reference: the caller asks AppKit where
/// the view is on the screen and passes that rectangle in. Every method takes the store lock itself.
/// </summary>
internal static class MacAccessibilityGeometry
{
    /// <summary>Gets the frame of a node in screen coordinates.</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="slot">The node.</param>
    /// <param name="content">The content view of the window in screen coordinates.</param>
    /// <returns>The frame, with the origin at the bottom left corner of the screen.</returns>
    internal static MacFrame ScreenFrame(NodeStore store, int slot, in MacFrame content)
    {
        lock (store.Gate)
        {
            var (x, y) = RelativeToWindow(store, slot);
            ref var node = ref store.At(slot);
            return new(content.X + x, content.Y + content.Height - (y + node.Height), node.Width, node.Height);
        }
    }

    /// <summary>Gets the frame of a node in the coordinates of its parent, with y growing upward from the bottom of the parent.</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="slot">The node.</param>
    /// <returns>The frame, or an empty frame for the root, which has no parent.</returns>
    internal static MacFrame ParentFrame(NodeStore store, int slot)
    {
        lock (store.Gate)
        {
            ref var node = ref store.At(slot);
            return node.Parent < 0 ? default : new MacFrame(node.X, store.At(node.Parent).Height - (node.Y + node.Height), node.Width, node.Height);
        }
    }

    /// <summary>Finds the deepest node under a point, looking at the later children first because they are drawn on top.</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="windowSlot">The window node the point is in.</param>
    /// <param name="content">The content view of the window in screen coordinates.</param>
    /// <param name="screenX">The distance of the point from the left of the screen.</param>
    /// <param name="screenY">The distance of the point from the bottom of the screen.</param>
    /// <returns>The slot of a node below the window, or -1 when the point hits nothing but the window.</returns>
    internal static int HitTest(NodeStore store, int windowSlot, in MacFrame content, double screenX, double screenY)
    {
        lock (store.Gate)
        {
            var x = screenX - content.X;
            var y = content.Y + content.Height - screenY;
            var children = store.At(windowSlot).Children;
            for (var index = children.Length - 1; index >= 0; index--)
            {
                ref var child = ref store.At(children[index]);
                var hit = HitTestNode(store, children[index], child.X, child.Y, x, y);
                if (hit >= 0)
                {
                    return hit;
                }
            }

            return -1;
        }
    }

    /// <summary>Finds the top level window a node is in.</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="slot">The node.</param>
    /// <returns>The window's slot, or -1.</returns>
    internal static int WindowOf(NodeStore store, int slot)
    {
        lock (store.Gate)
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

    /// <summary>Gets the position of a node's top left corner relative to the top left corner of its window, with y growing downward. The caller holds the lock.</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="slot">The node.</param>
    /// <returns>The position.</returns>
    private static (int X, int Y) RelativeToWindow(NodeStore store, int slot)
    {
        var x = 0;
        var y = 0;
        for (var current = slot; current >= 0; current = store.At(current).Parent)
        {
            ref var node = ref store.At(current);
            if (node.ControlType == AutomationControlType.Window)
            {
                break;
            }

            x += node.X;
            y += node.Y;
        }

        return (x, y);
    }

    /// <summary>Finds the deepest node under a point in a subtree. The caller holds the lock.</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="slot">The root of the subtree.</param>
    /// <param name="originX">The position of the subtree root's left edge in window coordinates.</param>
    /// <param name="originY">The position of the subtree root's top edge in window coordinates.</param>
    /// <param name="pointX">The position of the point in window coordinates.</param>
    /// <param name="pointY">The position of the point in window coordinates, measured from the top.</param>
    /// <returns>The slot, or -1 when the point is outside the subtree root.</returns>
    private static int HitTestNode(NodeStore store, int slot, int originX, int originY, double pointX, double pointY)
    {
        ref var node = ref store.At(slot);
        if (pointX < originX || pointY < originY || pointX >= originX + node.Width || pointY >= originY + node.Height)
        {
            return -1;
        }

        var children = node.Children;
        for (var index = children.Length - 1; index >= 0; index--)
        {
            ref var child = ref store.At(children[index]);
            var hit = HitTestNode(store, children[index], originX + child.X, originY + child.Y, pointX, pointY);
            if (hit >= 0)
            {
                return hit;
            }
        }

        return slot;
    }
}
