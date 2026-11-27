// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Application.cs.
using System.Windows.Navigation;

namespace System.Windows;

/// <content>The startup window that <see cref="StartupUri"/> names.</content>
public partial class Application
{
    /// <summary>Creates the window that <see cref="StartupUri"/> names.</summary>
    /// <param name="uri">The startup URI, absolute or relative to the application.</param>
    /// <returns>
    /// The registered or compiled <see cref="Window"/>; for any other root, such as a <see cref="Controls.Page"/>, a <see cref="NavigationWindow"/> that presents it,
    /// as WPF creates it; for a web address, a <see cref="NavigationWindow"/> that navigates to it.
    /// </returns>
    private Window CreateStartupWindow(Uri uri)
    {
        if (_pages.TryGetValue(uri.OriginalString, out var factory))
        {
            return factory();
        }

        var target = NavigationDestination.Resolve(uri, ApplicationMarkupBaseUri);
        if (target.Kind == NavigationDestinationKind.Web)
        {
            var webHost = new NavigationWindow();
            _ = webHost.Navigate(uri);
            return webHost;
        }

        var root = NavigationContentLoader.LoadLocal(target, false, out var response, out _);
        response?.Close();
        if (root is Window window)
        {
            return window;
        }

        var host = new NavigationWindow();
        _ = host.NavigationService.NavigateToLoaded(target.DisplayUri, root);
        return host;
    }
}
