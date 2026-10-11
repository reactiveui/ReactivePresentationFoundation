// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Navigation/NavigationService.cs.
using System.Windows.Controls;
using MS.Internal.Utility;

namespace System.Windows.Navigation;

/// <content>The names of journal entries, which the back and forward drop-downs show.</content>
public sealed partial class NavigationService
{
    /// <summary>Finds the name of the journal entry of the current content.</summary>
    /// <param name="state">The custom state saved with the entry, if any.</param>
    /// <returns>
    /// The name the state gives, else the attached name of the content, else its title if it is a page, with the fragment of the address appended
    /// to either of the last two; else the title of the navigation window with the address in parentheses, else the address, else "Untitled".
    /// </returns>
    private string GetEntryName(CustomContentState? state)
    {
        var name = state?.JournalEntryName;
        if (!string.IsNullOrEmpty(name))
        {
            return name;
        }

        name = GetContentName();
        if (!string.IsNullOrEmpty(name))
        {
            return AppendFragment(name);
        }

        // The window title is used only for the top-level navigator; the title of a page is a shortcut to it.
        if (_host is NavigationWindow { Title.Length: > 0 } window)
        {
            return _currentSource is null ? window.Title : $"{window.Title} ({JournalEntry.GetDisplayName(_currentSource, JournalEntry.SiteOfOrigin)})";
        }

        return _currentSource is null ? NavigationResources.Untitled : JournalEntry.GetDisplayName(_currentSource, JournalEntry.SiteOfOrigin);
    }

    /// <summary>Reads the name that the current content gives its entry.</summary>
    /// <returns>The attached name, else the title of a page, or null when the content gives none.</returns>
    private string? GetContentName()
    {
        if (_content is not DependencyObject element)
        {
            return null;
        }

        var name = JournalEntry.GetName(element);
        return string.IsNullOrEmpty(name) && element is Page page ? page.Title : name;
    }

    /// <summary>Appends the fragment of the current address to a name.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The name, followed by a number sign and the fragment when the address has one.</returns>
    private string AppendFragment(string name)
    {
        if (_currentSource is null)
        {
            return name;
        }

        var fragment = BindUriHelper.GetFragmentWithMarker(_currentSource).TrimStart(FragmentMarker);
        return fragment.Length == 0 ? name : $"{name}{FragmentMarker}{fragment}";
    }
}
