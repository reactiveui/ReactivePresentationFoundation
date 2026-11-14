// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonCommands.cs.
using System.Windows.Input;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Provides the commands of the ribbon, which its context menus raise.</summary>
public static class RibbonCommands
{
    /// <summary>Gets the command that adds a control to the quick access toolbar.</summary>
    public static RoutedUICommand AddToQuickAccessToolBarCommand { get; } = new(RibbonStrings.AddToQuickAccessToolBar, "AddToQuickAccessToolBar", typeof(RibbonCommands));

    /// <summary>Gets the command that removes a control from the quick access toolbar.</summary>
    public static RoutedUICommand RemoveFromQuickAccessToolBarCommand { get; } =
        new(RibbonStrings.RemoveFromQuickAccessToolBar, "RemoveFromQuickAccessToolBar", typeof(RibbonCommands));

    /// <summary>Gets the command that minimizes the ribbon.</summary>
    public static RoutedUICommand MinimizeRibbonCommand { get; } = new(RibbonStrings.MinimizeTheRibbon, "MinimizeRibbon", typeof(RibbonCommands));

    /// <summary>Gets the command that maximizes the ribbon.</summary>
    public static RoutedUICommand MaximizeRibbonCommand { get; } = new(RibbonStrings.MaximizeTheRibbon, "MaximizeRibbon", typeof(RibbonCommands));

    /// <summary>Gets the command that shows the quick access toolbar above the ribbon.</summary>
    public static RoutedUICommand ShowQuickAccessToolBarAboveRibbonCommand { get; } =
        new(RibbonStrings.ShowQuickAccessToolBarAbove, "ShowQuickAccessToolBarAboveRibbon", typeof(RibbonCommands));

    /// <summary>Gets the command that shows the quick access toolbar below the ribbon.</summary>
    public static RoutedUICommand ShowQuickAccessToolBarBelowRibbonCommand { get; } =
        new(RibbonStrings.ShowQuickAccessToolBarBelow, "ShowQuickAccessToolBarBelowRibbon", typeof(RibbonCommands));
}
