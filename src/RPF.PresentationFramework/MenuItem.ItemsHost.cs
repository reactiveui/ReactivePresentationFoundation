// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <content>Keeps the panel that hosts the items of the menu item inside its submenu.</content>
public partial class MenuItem
{
    /// <inheritdoc/>
    internal override bool TryPlaceItemsHost(Panel previous, Panel current)
    {
        if (!ReferenceEquals(_submenu.Child, previous))
        {
            return false;
        }

        // The host of a menu item is the child of its submenu.
        _submenu.Child = current;
        return true;
    }

    /// <inheritdoc/>
    internal override void OnItemsHostReplaced(Panel previous, Panel current) => current.DataContext = DataContext;
}
