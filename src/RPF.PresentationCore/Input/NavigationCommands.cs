// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Provides the standard navigation commands, such as browsing, paging and zooming.</summary>
public static class NavigationCommands
{
    /// <summary>Gets the command that browses back to the previous location.</summary>
    public static RoutedUICommand BrowseBack { get; } = new(
        "Browse Back",
        nameof(BrowseBack),
        typeof(NavigationCommands),
        new() { new KeyGesture(Key.Left, ModifierKeys.Alt), new KeyGesture(Key.BrowserBack) });

    /// <summary>Gets the command that browses forward to the next location.</summary>
    public static RoutedUICommand BrowseForward { get; } = new(
        "Browse Forward",
        nameof(BrowseForward),
        typeof(NavigationCommands),
        new() { new KeyGesture(Key.Right, ModifierKeys.Alt), new KeyGesture(Key.BrowserForward) });

    /// <summary>Gets the command that browses to the home location.</summary>
    public static RoutedUICommand BrowseHome { get; } = new(
        "Browse Home",
        nameof(BrowseHome),
        typeof(NavigationCommands),
        new() { new KeyGesture(Key.Home, ModifierKeys.Alt), new KeyGesture(Key.BrowserHome) });

    /// <summary>Gets the command that stops the current browse operation.</summary>
    public static RoutedUICommand BrowseStop { get; } = new("Browse Stop", nameof(BrowseStop), typeof(NavigationCommands), new() { new KeyGesture(Key.BrowserStop) });

    /// <summary>Gets the command that decreases the zoom level.</summary>
    public static RoutedUICommand DecreaseZoom { get; } = new("Decrease Zoom", nameof(DecreaseZoom), typeof(NavigationCommands), new() { new KeyGesture(Key.OemMinus, ModifierKeys.Control) });

    /// <summary>Gets the command that opens the favorites.</summary>
    public static RoutedUICommand Favorites { get; } = new(
        "Favorites",
        nameof(Favorites),
        typeof(NavigationCommands),
        new() { new KeyGesture(Key.I, ModifierKeys.Control), new KeyGesture(Key.BrowserFavorites) });

    /// <summary>Gets the command that navigates to the first page.</summary>
    public static RoutedUICommand FirstPage { get; } = new("First Page", nameof(FirstPage), typeof(NavigationCommands), new() { new KeyGesture(Key.Home, ModifierKeys.Control) });

    /// <summary>Gets the command that navigates to a page by number.</summary>
    public static RoutedUICommand GoToPage { get; } = new("Go To Page", nameof(GoToPage), typeof(NavigationCommands), new() { new KeyGesture(Key.G, ModifierKeys.Control) });

    /// <summary>Gets the command that increases the zoom level.</summary>
    public static RoutedUICommand IncreaseZoom { get; } = new("Increase Zoom", nameof(IncreaseZoom), typeof(NavigationCommands), new() { new KeyGesture(Key.OemPlus, ModifierKeys.Control) });

    /// <summary>Gets the command that navigates to the last page.</summary>
    public static RoutedUICommand LastPage { get; } = new("Last Page", nameof(LastPage), typeof(NavigationCommands), new() { new KeyGesture(Key.End, ModifierKeys.Control) });

    /// <summary>Gets the command that navigates through the journal.</summary>
    public static RoutedUICommand NavigateJournal { get; } = new("Navigate Journal", nameof(NavigateJournal), typeof(NavigationCommands), new());

    /// <summary>Gets the command that navigates to the next page.</summary>
    public static RoutedUICommand NextPage { get; } = new("Next Page", nameof(NextPage), typeof(NavigationCommands), new() { new KeyGesture(Key.PageDown, ModifierKeys.Control) });

    /// <summary>Gets the command that navigates to the previous page.</summary>
    public static RoutedUICommand PreviousPage { get; } = new("Previous Page", nameof(PreviousPage), typeof(NavigationCommands), new() { new KeyGesture(Key.PageUp, ModifierKeys.Control) });

    /// <summary>Gets the command that refreshes the content.</summary>
    public static RoutedUICommand Refresh { get; } = new("Refresh", nameof(Refresh), typeof(NavigationCommands), new() { new KeyGesture(Key.F5), new KeyGesture(Key.BrowserRefresh) });

    /// <summary>Gets the command that opens search.</summary>
    public static RoutedUICommand Search { get; } = new("Search", nameof(Search), typeof(NavigationCommands), new() { new KeyGesture(Key.E, ModifierKeys.Control), new KeyGesture(Key.BrowserSearch) });

    /// <summary>Gets the command that changes the zoom level.</summary>
    public static RoutedUICommand Zoom { get; } = new("Zoom", nameof(Zoom), typeof(NavigationCommands), new());
}
