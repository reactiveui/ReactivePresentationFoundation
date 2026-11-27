// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Net;

namespace System.Windows.Navigation;

/// <summary>Provides data for the cancelable <c>Navigating</c> event.</summary>
public class NavigatingCancelEventArgs : CancelEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="NavigatingCancelEventArgs"/> class for a bare request.</summary>
    /// <param name="uri">The requested destination, if it has a URI.</param>
    /// <param name="mode">The navigation history operation.</param>
    /// <param name="navigator">The object performing the navigation.</param>
    internal NavigatingCancelEventArgs(Uri? uri, NavigationMode mode, object navigator)
        : this(uri, null, null, null, mode, null, navigator)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="NavigatingCancelEventArgs"/> class.</summary>
    /// <param name="uri">The requested destination, if it has a URI.</param>
    /// <param name="content">The target content.</param>
    /// <param name="targetContentState">The state targeted by a journal navigation.</param>
    /// <param name="contentStateToSave">The state to save for the leaving content.</param>
    /// <param name="mode">The navigation history operation.</param>
    /// <param name="extraData">The application supplied navigation data.</param>
    /// <param name="navigator">The object performing the navigation.</param>
    internal NavigatingCancelEventArgs(
        Uri? uri,
        object? content,
        CustomContentState? targetContentState,
        CustomContentState? contentStateToSave,
        NavigationMode mode,
        object? extraData,
        object navigator)
    {
        Uri = uri;
        Content = content;
        TargetContentState = targetContentState;
        ContentStateToSave = contentStateToSave;
        NavigationMode = mode;
        ExtraData = extraData;
        Navigator = navigator;
    }

    /// <summary>Gets the requested destination URI, when one is available.</summary>
    public Uri? Uri { get; }

    /// <summary>Gets the content being navigated to, when it is already loaded.</summary>
    public object? Content { get; }

    /// <summary>Gets the application data supplied with the navigation.</summary>
    public object? ExtraData { get; }

    /// <summary>Gets the history operation being performed.</summary>
    public NavigationMode NavigationMode { get; }

    /// <summary>Gets the navigator that raised the event.</summary>
    public object Navigator { get; }

    /// <summary>Gets a value indicating whether the navigator initiated the navigation.</summary>
    public bool IsNavigationInitiator { get; } = true;

    /// <summary>Gets the web request associated with the navigation, when available.</summary>
    public WebRequest? WebRequest { get; internal set; }

    /// <summary>Gets or sets the history state to save for the leaving content.</summary>
    public CustomContentState? ContentStateToSave { get; set; }

    /// <summary>Gets the history state targeted by the navigation, when available.</summary>
    public CustomContentState? TargetContentState { get; }
}
