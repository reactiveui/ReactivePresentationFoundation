// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedHyperlink.cs.
using System.Windows.Navigation;

namespace System.Windows.Documents;

/// <summary>Helpers for hyperlinks that point at named elements of fixed content.</summary>
internal static class FixedHyperLink
{
    /// <summary>Handles fragment navigation of a navigator whose content is fixed content.</summary>
    /// <param name="sender">The navigation service or its host element.</param>
    /// <param name="e">The fragment data.</param>
    internal static void FragmentHandler(object sender, FragmentNavigationEventArgs e)
    {
        var service = sender as NavigationService ?? (sender as DependencyObject is { } element ? NavigationService.GetNavigationService(element) : null);
        if (service?.Content is not IFixedNavigate fixedNavigate)
        {
            return;
        }

        fixedNavigate.Navigate(e.Fragment);
        e.Handled = true;
    }

    /// <summary>Scrolls the element with the given name into view.</summary>
    /// <param name="elementHost">The fixed content, as an <see cref="IFixedNavigate"/>.</param>
    /// <param name="elementID">The name of the element.</param>
    internal static void NavigateToElement(object elementHost, string elementID)
    {
        if (((IFixedNavigate)elementHost).FindElementByID(elementID, out _) is not FrameworkElement targetElement)
        {
            return;
        }

        if (targetElement is FixedPage)
        {
            // For a page, scrolling to the page position is enough.
            targetElement.BringIntoView();
        }
        else
        {
            targetElement.BringIntoView(VisualTreeHelper.GetContentBounds(targetElement));
        }
    }
}
