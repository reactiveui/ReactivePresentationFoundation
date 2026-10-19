// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Primitives;

/// <summary>Displays a horizontal strip of <see cref="StatusBarItem"/> entries.</summary>
public class StatusBar : ItemsControl
{
    /// <summary>Initializes a new instance of the status bar with horizontal item presentation.</summary>
    public StatusBar() => ItemPresentation.Orientation = Orientation.Horizontal;

    /// <summary>Creates a status bar item container for each non-container item.</summary>
    /// <returns>A new status bar item container.</returns>
    protected override DependencyObject GetContainerForItemOverride() => new StatusBarItem();

    /// <summary>Uses existing status bar items directly as their own containers.</summary>
    /// <param name="item">The item being added.</param>
    /// <returns>True when the item is a status bar item.</returns>
    protected override bool IsItemItsOwnContainerOverride(object item) => item is StatusBarItem;
}
