// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf CommandConverter.cs, licensed under the MIT license.

namespace System.Windows.Input;

/// <summary>Converts command names using standard command lookup.</summary>
public sealed partial class CommandConverter
{
    /// <summary>Looks up a standard Navigation command.</summary>
    /// <param name="name">The command name.</param>
    /// <returns>The matching command, or null.</returns>
    private static RoutedUICommand? GetNavigationCommand(string name) => name switch
    {
        "BrowseBack" => NavigationCommands.BrowseBack,
        "BrowseForward" => NavigationCommands.BrowseForward,
        "BrowseHome" => NavigationCommands.BrowseHome,
        "BrowseStop" => NavigationCommands.BrowseStop,
        "Refresh" => NavigationCommands.Refresh,
        "Favorites" => NavigationCommands.Favorites,
        "Search" => NavigationCommands.Search,
        "IncreaseZoom" => NavigationCommands.IncreaseZoom,
        "DecreaseZoom" => NavigationCommands.DecreaseZoom,
        "Zoom" => NavigationCommands.Zoom,
        "NextPage" => NavigationCommands.NextPage,
        "PreviousPage" => NavigationCommands.PreviousPage,
        "FirstPage" => NavigationCommands.FirstPage,
        "LastPage" => NavigationCommands.LastPage,
        "GoToPage" => NavigationCommands.GoToPage,
        "NavigateJournal" => NavigationCommands.NavigateJournal,
        _ => null
    };
}
