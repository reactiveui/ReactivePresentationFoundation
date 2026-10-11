// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Defines the different roles that a <see cref="MenuItem" /> can have.</summary>
public enum MenuItemRole
{
    /// <summary>Top-level menu item that can invoke commands.</summary>
    TopLevelItem = 0,

    /// <summary>Header for top-level menus.</summary>
    TopLevelHeader = 1,

    /// <summary>Menu item in a submenu that can invoke commands.</summary>
    SubmenuItem = 2,

    /// <summary>Header for a submenu.</summary>
    SubmenuHeader = 3,
}
