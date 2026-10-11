// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.MacOS;

/// <summary>What a screen reader can ask an element to do. The rules that decide which request an action becomes use this seam, so they run against a fake.</summary>
internal interface IMacAccessibilityRequests
{
    /// <summary>Starts one of a node's actions.</summary>
    /// <param name="slot">The node.</param>
    /// <param name="index">The action's number among the actions the node offers.</param>
    /// <returns>Whether the node has such an action.</returns>
    bool DoAction(int slot, int index);

    /// <summary>Sets the value of a range node.</summary>
    /// <param name="slot">The node.</param>
    /// <param name="value">The new value.</param>
    /// <returns>Whether the request was started.</returns>
    bool SetValue(int slot, double value);

    /// <summary>Moves the keyboard focus to a node.</summary>
    /// <param name="slot">The node.</param>
    /// <returns>Whether the request was started.</returns>
    bool GrabFocus(int slot);

    /// <summary>Selects text in a text node.</summary>
    /// <param name="slot">The node.</param>
    /// <param name="start">Where the selection starts.</param>
    /// <param name="end">The offset after the last selected character.</param>
    /// <returns>Whether the request was started.</returns>
    bool SetSelection(int slot, int start, int end);

    /// <summary>Replaces the whole text of an editable node.</summary>
    /// <param name="slot">The node.</param>
    /// <param name="text">The new text.</param>
    /// <returns>Whether the request was started.</returns>
    bool SetText(int slot, string text);

    /// <summary>Selects or deselects one child of a selection container.</summary>
    /// <param name="slot">The child node.</param>
    /// <param name="selected">Whether the child should be selected.</param>
    /// <returns>Whether the request was started.</returns>
    bool SetChildSelected(int slot, bool selected);
}
