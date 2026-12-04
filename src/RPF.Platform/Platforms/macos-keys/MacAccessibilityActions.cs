// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Numerics;
using RPF.Accessibility;
using RPF.Accessibility.Mirror;

namespace RPF.Platform.MacOS;

/// <summary>Decides which request of the mirror an action of <c>NSAccessibility</c> becomes, and which actions an element offers.</summary>
internal static class MacAccessibilityActions
{
    /// <summary>The number of steps a range without a small change is divided into.</summary>
    private const int DefaultSteps = 10;

    /// <summary>The distance below which two values of a range count as equal.</summary>
    private const double Tolerance = 1E-9;

    /// <summary>Tells whether an element offers an action, so that selectors it must not answer are refused.</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="slot">The node.</param>
    /// <param name="action">The action.</param>
    /// <returns>Whether the element offers the action.</returns>
    internal static bool IsOffered(NodeStore store, int slot, MacAccessibilityAction action)
    {
        lock (store.Gate)
        {
            ref var node = ref store.At(slot);
            return action switch
            {
                MacAccessibilityAction.Press => PressFlag(node.Actions) != AccessibleActions.None,
                MacAccessibilityAction.ShowMenu => CanShowMenu(store, slot),
                _ => CanStep(ref node),
            };
        }
    }

    /// <summary>Carries out an action.</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="requests">The requests of the mirror.</param>
    /// <param name="slot">The node.</param>
    /// <param name="action">The action.</param>
    /// <returns>Whether the request was started; the answer of <c>accessibilityPerformPress</c> and its siblings.</returns>
    internal static bool Perform(NodeStore store, IMacAccessibilityRequests requests, int slot, MacAccessibilityAction action) => action switch
    {
        MacAccessibilityAction.Press => Press(store, requests, slot),
        MacAccessibilityAction.ShowMenu => ShowMenu(store, requests, slot),
        MacAccessibilityAction.Increment => Step(store, requests, slot, 1),
        _ => Step(store, requests, slot, -1),
    };

    /// <summary>Gets the slots of the children that are selected.</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="slot">The container.</param>
    /// <returns>The selected children in order; empty when the node is not a selection container.</returns>
    internal static int[] SelectedChildren(NodeStore store, int slot)
    {
        lock (store.Gate)
        {
            ref var node = ref store.At(slot);
            if ((node.Capabilities & AccessibleCapabilities.Selection) == 0)
            {
                return [];
            }

            var children = node.Children;
            var selected = new List<int>(children.Length);
            for (var index = 0; index < children.Length; index++)
            {
                if ((store.At(children[index]).States & AccessibleStates.Selected) != 0)
                {
                    selected.Add(children[index]);
                }
            }

            return [.. selected];
        }
    }

    /// <summary>Selects or deselects the children of a container the way <c>setAccessibilitySelectedChildren:</c> asks.</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="requests">The requests of the mirror.</param>
    /// <param name="slot">The container.</param>
    /// <param name="selected">The children that are to be selected; every other child is deselected.</param>
    /// <returns>Whether the node is a selection container.</returns>
    internal static bool SetSelectedChildren(NodeStore store, IMacAccessibilityRequests requests, int slot, ReadOnlySpan<int> selected)
    {
        int[] children;
        lock (store.Gate)
        {
            ref var node = ref store.At(slot);
            if ((node.Capabilities & AccessibleCapabilities.Selection) == 0)
            {
                return false;
            }

            children = node.Children;
        }

        for (var index = 0; index < children.Length; index++)
        {
            _ = requests.SetChildSelected(children[index], selected.Contains(children[index]));
        }

        return true;
    }

    /// <summary>Gets the number of the action in the list of actions a node offers.</summary>
    /// <param name="actions">The actions the node offers.</param>
    /// <param name="flag">One of them.</param>
    /// <returns>The number, which is the count of offered actions before it.</returns>
    internal static int IndexOf(AccessibleActions actions, AccessibleActions flag) => BitOperations.PopCount((uint)actions & ((uint)flag - 1));

    /// <summary>Picks the action a press runs.</summary>
    /// <param name="actions">The actions the node offers.</param>
    /// <returns>Click first, then toggle, select and last expand or collapse; none when the node offers no action.</returns>
    private static AccessibleActions PressFlag(AccessibleActions actions)
    {
        if ((actions & AccessibleActions.Click) != 0)
        {
            return AccessibleActions.Click;
        }

        if ((actions & AccessibleActions.Toggle) != 0)
        {
            return AccessibleActions.Toggle;
        }

        return (actions & AccessibleActions.Select) != 0 ? AccessibleActions.Select : actions & AccessibleActions.ExpandCollapse;
    }

    /// <summary>Tells whether a node can open a menu or popup. The caller holds the lock.</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="slot">The node.</param>
    /// <returns>Whether it can.</returns>
    private static bool CanShowMenu(NodeStore store, int slot)
    {
        ref var node = ref store.At(slot);
        if ((node.Actions & AccessibleActions.ExpandCollapse) == 0)
        {
            return false;
        }

        var role = MacAccessibilityRoles.Of(store, slot).Role;
        var popup = (node.States & AccessibleStates.HasPopup) != 0;
        return popup || role is MacAccessibilityNames.ComboBox or MacAccessibilityNames.MenuButton or MacAccessibilityNames.MenuItem or MacAccessibilityNames.MenuBarItem;
    }

    /// <summary>Tells whether the value of a node can be stepped.</summary>
    /// <param name="node">The node.</param>
    /// <returns>Whether it is a range that can be changed.</returns>
    private static bool CanStep(ref NodeData node) =>
        (node.Capabilities & AccessibleCapabilities.RangeValue) != 0 && (node.States & AccessibleStates.ReadOnly) == 0;

    /// <summary>Presses an element.</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="requests">The requests of the mirror.</param>
    /// <param name="slot">The node.</param>
    /// <returns>Whether the request was started.</returns>
    private static bool Press(NodeStore store, IMacAccessibilityRequests requests, int slot)
    {
        AccessibleActions actions;
        lock (store.Gate)
        {
            actions = store.At(slot).Actions;
        }

        var flag = PressFlag(actions);
        return flag != AccessibleActions.None && requests.DoAction(slot, IndexOf(actions, flag));
    }

    /// <summary>Opens the menu or popup of an element.</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="requests">The requests of the mirror.</param>
    /// <param name="slot">The node.</param>
    /// <returns>Whether the menu is open or opening.</returns>
    private static bool ShowMenu(NodeStore store, IMacAccessibilityRequests requests, int slot)
    {
        AccessibleActions actions;
        bool open;
        lock (store.Gate)
        {
            if (!CanShowMenu(store, slot))
            {
                return false;
            }

            ref var node = ref store.At(slot);
            actions = node.Actions;
            open = (node.States & AccessibleStates.Expanded) != 0;
        }

        return open || requests.DoAction(slot, IndexOf(actions, AccessibleActions.ExpandCollapse));
    }

    /// <summary>Moves the value of a range element by one step.</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="requests">The requests of the mirror.</param>
    /// <param name="slot">The node.</param>
    /// <param name="direction">1 to raise the value, -1 to lower it.</param>
    /// <returns>Whether a new value was requested.</returns>
    private static bool Step(NodeStore store, IMacAccessibilityRequests requests, int slot, int direction)
    {
        double target;
        lock (store.Gate)
        {
            ref var node = ref store.At(slot);
            if (!CanStep(ref node))
            {
                return false;
            }

            var step = node.Step > 0 ? node.Step : (node.Maximum - node.Minimum) / DefaultSteps;
            target = Math.Min(Math.Max(node.Current + (direction * step), node.Minimum), node.Maximum);
            if (Math.Abs(target - node.Current) < Tolerance)
            {
                return false;
            }
        }

        return requests.SetValue(slot, target);
    }
}
