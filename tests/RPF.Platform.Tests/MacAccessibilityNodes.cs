// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using RPF.Accessibility;
using RPF.Accessibility.Mirror;

namespace RPF.Platform.Tests;

/// <summary>Builds node tables by hand, so the rules of the macOS accessibility bridge are checked without a window or a peer.</summary>
internal static class MacAccessibilityNodes
{
    /// <summary>Makes a table that holds only the application root.</summary>
    /// <param name="backend">The backend that makes the tags, or null.</param>
    /// <returns>The table.</returns>
    internal static NodeStore Create(IAccessibilityBackend? backend = null) => new(backend);

    /// <summary>Adds an enabled and showing node below a parent.</summary>
    /// <param name="store">The table.</param>
    /// <param name="parent">The parent slot.</param>
    /// <param name="type">The control type.</param>
    /// <param name="name">The accessible name.</param>
    /// <param name="bounds">The left, top, width and height relative to the parent.</param>
    /// <returns>The slot of the new node.</returns>
    internal static int Add(NodeStore store, int parent, AutomationControlType type, string name, (int X, int Y, int Width, int Height) bounds = default)
    {
        lock (store.Gate)
        {
            var slot = store.Allocate(null, parent);
            ref var node = ref store.At(slot);
            node.ControlType = type;
            node.Name = name;
            node.States = AccessibleStates.Enabled | AccessibleStates.Showing;
            node.X = bounds.X;
            node.Y = bounds.Y;
            node.Width = bounds.Width;
            node.Height = bounds.Height;
            ref var owner = ref store.At(parent);
            owner.ReplaceChildren([.. owner.Children, slot]);
            return slot;
        }
    }

    /// <summary>Gives a node the data of a range element.</summary>
    /// <param name="store">The table.</param>
    /// <param name="slot">The node.</param>
    /// <param name="current">The value.</param>
    /// <param name="minimum">The smallest value.</param>
    /// <param name="maximum">The largest value.</param>
    /// <param name="step">The small change.</param>
    internal static void MakeRange(NodeStore store, int slot, double current, double minimum, double maximum, double step)
    {
        lock (store.Gate)
        {
            ref var node = ref store.At(slot);
            node.Capabilities |= AccessibleCapabilities.RangeValue;
            node.Current = current;
            node.Minimum = minimum;
            node.Maximum = maximum;
            node.Step = step;
        }
    }

    /// <summary>Gives a node text and a caret.</summary>
    /// <param name="store">The table.</param>
    /// <param name="slot">The node.</param>
    /// <param name="text">The text.</param>
    /// <param name="caret">The caret offset.</param>
    /// <param name="selectionStart">The first selected offset.</param>
    /// <param name="selectionEnd">The offset after the selection.</param>
    internal static void MakeText(NodeStore store, int slot, string text, int caret, int selectionStart, int selectionEnd)
    {
        lock (store.Gate)
        {
            ref var node = ref store.At(slot);
            node.Capabilities |= AccessibleCapabilities.Text | AccessibleCapabilities.EditableText;
            node.Text = text;
            node.Caret = caret;
            node.SelectionStart = selectionStart;
            node.SelectionEnd = selectionEnd;
        }
    }

    /// <summary>Sets the actions and states of a node.</summary>
    /// <param name="store">The table.</param>
    /// <param name="slot">The node.</param>
    /// <param name="actions">The actions the node offers.</param>
    /// <param name="states">The states to add to the ones the node has.</param>
    internal static void Offer(NodeStore store, int slot, AccessibleActions actions, AccessibleStates states = AccessibleStates.None)
    {
        lock (store.Gate)
        {
            ref var node = ref store.At(slot);
            node.Actions = actions;
            node.Capabilities |= AccessibleCapabilities.Actions;
            node.States |= states;
        }
    }
}
