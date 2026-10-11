// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations

namespace System.Windows.Controls;

/// <summary>Scrolling and anchor members of <see cref="ListBox"/>.</summary>
public partial class ListBox
{
    /// <summary>Gets the container of the item that was acted on last by a pointer gesture or a key, or null when there is none or it is not realized.</summary>
    internal ListBoxItem LastActionItem => _current is { } state ? state.Container ?? state.Item as ListBoxItem : null;

    /// <summary>Gets or sets the item that anchors range selection.</summary>
    protected internal object AnchorItem
    {
        get => _anchor?.Item;
        set
        {
            var index = value is null ? -1 : Items.IndexOf(value);
            _anchor = index >= 0 && index < _states.Count ? _states[index] : null;
        }
    }

    /// <summary>Scrolls the container of an item into view.</summary>
    /// <param name="item">The item to reveal.</param>
    public void ScrollIntoView(object item)
    {
        ArgumentNullException.ThrowIfNull(item);
        BringItemIntoView(item);
    }
}
