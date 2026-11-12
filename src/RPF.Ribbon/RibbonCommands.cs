// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Represents the ribbon commands.</summary>
public static class RibbonCommands
{
    /// <summary>Gets the add to quick access tool bar command.</summary>
    public static RoutedUICommand AddToQuickAccessToolBarCommand { get; } = new();

    /// <summary>Gets the maximize ribbon command.</summary>
    public static RoutedUICommand MaximizeRibbonCommand { get; } = new();

    /// <summary>Gets the minimize ribbon command.</summary>
    public static RoutedUICommand MinimizeRibbonCommand { get; } = new();

    /// <summary>Gets the remove from quick access tool bar command.</summary>
    public static RoutedUICommand RemoveFromQuickAccessToolBarCommand { get; } = new();

    /// <summary>Gets the show quick access tool bar above ribbon command.</summary>
    public static RoutedUICommand ShowQuickAccessToolBarAboveRibbonCommand { get; } = new();

    /// <summary>Gets the show quick access tool bar below ribbon command.</summary>
    public static RoutedUICommand ShowQuickAccessToolBarBelowRibbonCommand { get; } = new();
}
