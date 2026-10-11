// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;

namespace System.Windows.Controls;

/// <summary>Holds the tool bars of a tray and keeps the tray's visual tree in step with the collection.</summary>
/// <param name="owner">The tray that owns the tool bars.</param>
internal sealed class ToolBarCollection(ToolBarTray owner) : Collection<ToolBar>
{
    /// <summary>Inserts a tool bar and makes it a child of the tray.</summary>
    /// <param name="index">The position to insert at.</param>
    /// <param name="item">The tool bar.</param>
    protected override void InsertItem(int index, ToolBar item)
    {
        ArgumentNullException.ThrowIfNull(item);
        base.InsertItem(index, item);
        owner.OnToolBarAdded(item);
    }

    /// <summary>Removes the tool bar at an index and detaches it from the tray.</summary>
    /// <param name="index">The position to remove.</param>
    protected override void RemoveItem(int index)
    {
        var removed = this[index];
        base.RemoveItem(index);
        owner.OnToolBarRemoved(removed);
    }

    /// <summary>Replaces the tool bar at an index and moves the tray's children to match.</summary>
    /// <param name="index">The position to replace.</param>
    /// <param name="item">The replacement tool bar.</param>
    protected override void SetItem(int index, ToolBar item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var replaced = this[index];
        base.SetItem(index, item);
        owner.OnToolBarRemoved(replaced);
        owner.OnToolBarAdded(item);
    }

    /// <summary>Removes every tool bar and detaches them from the tray.</summary>
    protected override void ClearItems()
    {
        List<ToolBar> removed = [.. this];
        base.ClearItems();
        foreach (var toolBar in removed)
        {
            owner.OnToolBarRemoved(toolBar);
        }
    }
}
