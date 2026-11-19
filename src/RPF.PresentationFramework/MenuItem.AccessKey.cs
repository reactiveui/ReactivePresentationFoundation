// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>Access key handling of <see cref="MenuItem"/>, ported from WPF.</summary>
public partial class MenuItem
{
    /// <summary>Focuses the item and, when no other item shares the key, clicks a leaf item or opens a header with the keyboard.</summary>
    /// <param name="e">The access key event.</param>
    protected override void OnAccessKey(AccessKeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnAccessKey(e);
        if (e.IsMultiple)
        {
            return;
        }

        Activate();
    }

    /// <summary>
    /// Makes the item the target of an access key in its header, and makes an item the scope of the access keys of its submenu, as WPF
    /// does: an open item for keys typed on itself, and any item for keys of the items it contains.
    /// </summary>
    /// <param name="sender">The menu item.</param>
    /// <param name="e">The access key query.</param>
    private static void OnAccessKeyPressed(object sender, AccessKeyPressedEventArgs e)
    {
        var menuItem = (MenuItem)sender;
        var isScope = false;
        if (e.Target is null)
        {
            if (Mouse.Captured is null or MenuBase)
            {
                e.Target = menuItem;
                isScope = ReferenceEquals(e.OriginalSource, menuItem) && menuItem.IsSubmenuOpen;
            }
            else
            {
                e.Handled = true;
            }
        }
        else if (e.Scope is null)
        {
            isScope = (!ReferenceEquals(e.Target, menuItem) && e.Target is MenuItem) || ContainsItemOf(menuItem, e.Source as DependencyObject);
        }

        if (!isScope)
        {
            return;
        }

        e.Scope = menuItem;
        e.Handled = true;
    }

    /// <summary>Reports whether an element is inside one of the containers of a menu item's own items.</summary>
    /// <param name="menuItem">The menu item.</param>
    /// <param name="source">The element the query came from.</param>
    /// <returns>Whether the element belongs to a submenu item of the menu item.</returns>
    private static bool ContainsItemOf(MenuItem menuItem, DependencyObject? source)
    {
        for (var current = source; current is not null; current = LogicalTreeHelper.GetParent(current) ?? (current as Visual)?.ParentVisual)
        {
            if (ReferenceEquals(current, menuItem))
            {
                return false;
            }

            if (current is UIElement element && ReferenceEquals(ItemsControlFromItemContainer(element), menuItem))
            {
                return true;
            }
        }

        return false;
    }
}
