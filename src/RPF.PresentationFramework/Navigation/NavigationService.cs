// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace System.Windows.Navigation;

/// <summary>Provides the navigation operations and events of a <see cref="Controls.Frame"/> or <see cref="NavigationWindow"/>.</summary>
[SuppressMessage("Design", "RCS1159", Justification = "WPF 10.0 declares these navigation events with their own delegate types.")]
[SuppressMessage("Design", "SST2304", Justification = "WPF 10.0 declares these navigation events with their own delegate types.")]
public sealed partial class NavigationService
{
    /// <summary>Stores the element that presents the navigated content.</summary>
    private readonly INavigatorHost _host;

    /// <summary>Stores the content currently presented.</summary>
    private object? _content;

    /// <summary>Stores the URI of the current content.</summary>
    private Uri? _currentSource;

    /// <summary>Stores the URI of the current or pending navigation.</summary>
    private Uri? _source;

    /// <summary>Stores whether a navigation is between <c>Navigating</c> and completion.</summary>
    private bool _navigating;

    /// <summary>Stores whether <see cref="StopLoading"/> was called during the current navigation.</summary>
    private bool _stopRequested;

    /// <summary>Stores whether XAML outside the application is shown in a browser instead of being parsed.</summary>
    private bool _sandboxExternalContent;

    /// <summary>Stores the web navigation whose request is in flight.</summary>
    private PendingNavigation? _pending;

    /// <summary>Stores the resolved destination of the current content, or null for content that was not loaded from a URI.</summary>
    private NavigationDestination? _currentTarget;

    /// <summary>Stores the absolute URI of the current content, including its fragment.</summary>
    private Uri? _currentResolved;

    /// <summary>Initializes a new instance of the <see cref="NavigationService"/> class.</summary>
    /// <param name="host">The element that presents the navigated content.</param>
    internal NavigationService(INavigatorHost host) => _host = host;

    /// <summary>Occurs when navigation to a fragment begins.</summary>
    public event FragmentNavigationEventHandler? FragmentNavigation;

    /// <summary>Occurs when the target content has been loaded and parsed.</summary>
    public event LoadCompletedEventHandler? LoadCompleted;

    /// <summary>Occurs when content has been found and navigation to it has started.</summary>
    public event NavigatedEventHandler? Navigated;

    /// <summary>Occurs when a new navigation is requested.</summary>
    public event NavigatingCancelEventHandler? Navigating;

    /// <summary>Occurs when an error is raised while navigating.</summary>
    public event NavigationFailedEventHandler? NavigationFailed;

    /// <summary>Occurs periodically while content is downloaded.</summary>
    public event NavigationProgressEventHandler? NavigationProgress;

    /// <summary>Occurs when navigation is stopped or canceled.</summary>
    public event NavigationStoppedEventHandler? NavigationStopped;

    /// <summary>Gets a value indicating whether a back entry exists.</summary>
    public bool CanGoBack => Journal?.Back.Count > 0;

    /// <summary>Gets a value indicating whether a forward entry exists.</summary>
    public bool CanGoForward => Journal?.Forward.Count > 0;

    /// <summary>Gets or sets the content that is currently presented.</summary>
    public object? Content
    {
        get => _content;
        set => Navigate(value);
    }

    /// <summary>Gets the URI of the content that is currently presented.</summary>
    public Uri? CurrentSource => _currentSource;

    /// <summary>Gets or sets the URI of the current or pending navigation.</summary>
    public Uri? Source
    {
        get => _source;
        set
        {
            if (value is null)
            {
                return;
            }

            _ = Navigate(value);
        }
    }

    /// <summary>Gets the journal used by this service.</summary>
    internal NavigationJournal? Journal => _host.Journal;

    /// <summary>Gets the navigator host.</summary>
    internal INavigatorHost Host => _host;

    /// <summary>Finds the navigation service that hosts an element.</summary>
    /// <param name="dependencyObject">The element to search from.</param>
    /// <returns>The hosting service, or null when the element is not hosted.</returns>
    public static NavigationService? GetNavigationService(DependencyObject dependencyObject)
    {
        ArgumentNullException.ThrowIfNull(dependencyObject);
        for (DependencyObject? current = dependencyObject; current is not null; current = GetParent(current))
        {
            if (current is INavigatorHost host)
            {
                return host.Service;
            }
        }

        return null;
    }

    /// <summary>Adds a journal entry that replays application state for the current content.</summary>
    /// <param name="state">The state to replay, or null to use <see cref="IProvideCustomContentState"/>.</param>
    public void AddBackEntry(CustomContentState? state)
    {
        if (_content is null)
        {
            throw new InvalidOperationException("The navigator has no content to add a back entry for.");
        }

        state ??= (_content as IProvideCustomContentState)?.GetContentState();
        if (state is null)
        {
            throw new InvalidOperationException($"{_content.GetType()} must implement IProvideCustomContentState or the Navigating event must supply state.");
        }

        var entry = CreateEntry(state);
        entry.Content = _content;
        Journal?.Back.Push(entry);
        Journal?.Forward.Clear();
    }

    /// <summary>Navigates to the most recent back entry.</summary>
    public void GoBack()
    {
        var entry = Journal?.Back.Peek() ?? throw new InvalidOperationException("There is no entry in the back history.");
        (entry.Service ?? this).NavigateToEntry(entry, NavigationMode.Back);
    }

    /// <summary>Navigates to the most recent forward entry.</summary>
    public void GoForward()
    {
        var entry = Journal?.Forward.Peek() ?? throw new InvalidOperationException("There is no entry in the forward history.");
        (entry.Service ?? this).NavigateToEntry(entry, NavigationMode.Forward);
    }

    /// <summary>Navigates to a URI or to already loaded content.</summary>
    /// <param name="root">A <see cref="Uri"/> or the content to present.</param>
    /// <returns><see langword="true"/> when navigation was not canceled.</returns>
    public bool Navigate(object? root) => Navigate(root, null);

    /// <summary>Navigates to a URI or to already loaded content, passing application data.</summary>
    /// <param name="root">A <see cref="Uri"/> or the content to present.</param>
    /// <param name="navigationState">The data passed to the navigation events.</param>
    /// <returns><see langword="true"/> when navigation was not canceled.</returns>
    public bool Navigate(object? root, object? navigationState) =>
        root is Uri uri ? Navigate(uri, navigationState) : NavigateCore(null, root, navigationState, NavigationMode.New, null);

    /// <summary>Navigates to a URI.</summary>
    /// <param name="source">The destination.</param>
    /// <returns><see langword="true"/> when navigation was not canceled.</returns>
    public bool Navigate(Uri source) => Navigate(source, null);

    /// <summary>Navigates to a URI, passing application data.</summary>
    /// <param name="source">The destination.</param>
    /// <param name="navigationState">The data passed to the navigation events.</param>
    /// <returns><see langword="true"/> when navigation was not canceled.</returns>
    public bool Navigate(Uri source, object? navigationState) => Navigate(source, navigationState, false);

    /// <summary>Navigates to a URI, optionally sandboxing external content.</summary>
    /// <param name="source">The destination.</param>
    /// <param name="navigationState">The data passed to the navigation events.</param>
    /// <param name="sandboxExternalContent">Whether XAML outside the application is shown in a <see cref="Controls.WebBrowser"/> instead of being parsed.</param>
    /// <returns><see langword="true"/> when navigation was not canceled.</returns>
    public bool Navigate(Uri source, object? navigationState, bool sandboxExternalContent)
    {
        ArgumentNullException.ThrowIfNull(source);
        _sandboxExternalContent = sandboxExternalContent;
        return NavigateCore(source, null, navigationState, NavigationMode.New, null);
    }

    /// <summary>Reloads the current content.</summary>
    public void Refresh()
    {
        if (_content is null)
        {
            return;
        }

        _ = NavigateCore(_currentResolved ?? _currentSource, _currentSource is null ? _content : null, null, NavigationMode.Refresh, null);
    }

    /// <summary>Removes the nearest back entry.</summary>
    /// <returns>The removed entry, or null when there is none.</returns>
    public JournalEntry? RemoveBackEntry() => Journal?.Back.Pop();

    /// <summary>Stops a navigation that is in progress.</summary>
    public void StopLoading()
    {
        _stopRequested |= _navigating;
        if (_pending is not { } pending)
        {
            return;
        }

        CancelPending(pending);
    }

    /// <summary>Gets the nearest visual or logical parent.</summary>
    /// <param name="current">The element.</param>
    /// <returns>The parent, or null.</returns>
    internal static DependencyObject? GetParent(DependencyObject current) =>
        (current as Visual is { } visual ? VisualTreeHelper.GetParent(visual) : null)
        ?? LogicalTreeHelper.GetParent(current)
        ?? (current as FrameworkElement)?.TemplatedParent;

    /// <summary>Presents content that was loaded from a URI, as if the navigation service had loaded it.</summary>
    /// <param name="source">The URI of the content.</param>
    /// <param name="content">The loaded content.</param>
    /// <returns><see langword="true"/> when navigation was not canceled.</returns>
    internal bool NavigateToLoaded(Uri source, object content) => NavigateCore(source, content, null, NavigationMode.New, null);
}
